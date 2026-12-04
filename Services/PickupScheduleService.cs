using System.Globalization;
using System.Text.RegularExpressions;

namespace SalongZodiak.Services;

public record DailyHours(TimeOnly Open, TimeOnly Close);

public record PickupDayOption(
    DateOnly Date,
    string DayLabel,
    string SubLabel,
    string HoursLabel,
    IReadOnlyList<string> TimeSlots);

public partial class PickupScheduleService
{
    private static readonly CultureInfo SvCulture = new("sv-SE");

    public static DateTime GetSwedishNow()
    {
        var utcNow = DateTime.UtcNow;
        foreach (var tzId in new[] { "Europe/Stockholm", "W. Europe Standard Time" })
        {
            try
            {
                var tz = TimeZoneInfo.FindSystemTimeZoneById(tzId);
                return TimeZoneInfo.ConvertTimeFromUtc(utcNow, tz);
            }
            catch
            {
                // Try fallback timezone ID
            }
        }

        return utcNow.AddHours(1);
    }

    public IReadOnlyList<PickupDayOption> GetAvailablePickupDays(string? openingHoursText, int daysAhead = 7)
    {
        var schedule = ParseOpeningHours(openingHoursText);
        var now = GetSwedishNow();
        var today = DateOnly.FromDateTime(now);
        var minTodayTime = TimeOnly.FromDateTime(now.AddMinutes(30));

        var result = new List<PickupDayOption>();

        for (var offset = 0; offset < 14 && result.Count < daysAhead; offset++)
        {
            var date = today.AddDays(offset);
            if (!schedule.TryGetValue(date.DayOfWeek, out var hours) || hours is null)
            {
                continue;
            }

            var slots = BuildSlotsForDay(hours, isToday: offset == 0, minTodayTime);
            if (slots.Count == 0)
            {
                continue;
            }

            var dayName = Capitalize(date.ToString("dddd", SvCulture));
            var shortDate = date.ToString("d MMM", SvCulture).TrimEnd('.');
            var dayLabel = offset switch
            {
                0 => "Idag",
                1 => "Imorgon",
                _ => dayName
            };
            var subLabel = offset <= 1 ? $"{Capitalize(date.ToString("ddd", SvCulture)).TrimEnd('.')} {shortDate}" : shortDate;
            var hoursLabel = $"{hours.Open:HH\\:mm}–{hours.Close:HH\\:mm}";

            result.Add(new PickupDayOption(date, dayLabel, subLabel, hoursLabel, slots));
        }

        return result;
    }

    private static List<string> BuildSlotsForDay(DailyHours hours, bool isToday, TimeOnly minTodayTime)
    {
        var slots = new List<string>();
        var cursor = hours.Open;

        while (cursor < hours.Close)
        {
            var next = cursor.AddHours(1);
            if (next > hours.Close)
            {
                next = hours.Close;
            }

            // Allow slot if it hasn't closed (and starts after prep cutoff, or for the final hour gives >=30m before close)
            if (!isToday || cursor >= minTodayTime || (next > minTodayTime && (next - minTodayTime).TotalMinutes >= 30))
            {
                slots.Add($"{cursor:HH\\:mm}–{next:HH\\:mm}");
            }

            if (next <= cursor) break;
            cursor = next;
        }

        return slots;
    }

    public static Dictionary<DayOfWeek, DailyHours?> ParseOpeningHours(string? text)
    {
        // Default Salong Zodiak opening hours from salongzodiak.se:
        // Vardagar 10:00–18:00 · Lör 10:00–16:00 · Sön 12:00–16:00
        var map = new Dictionary<DayOfWeek, DailyHours?>
        {
            [DayOfWeek.Monday] = new(new TimeOnly(10, 0), new TimeOnly(18, 0)),
            [DayOfWeek.Tuesday] = new(new TimeOnly(10, 0), new TimeOnly(18, 0)),
            [DayOfWeek.Wednesday] = new(new TimeOnly(10, 0), new TimeOnly(18, 0)),
            [DayOfWeek.Thursday] = new(new TimeOnly(10, 0), new TimeOnly(18, 0)),
            [DayOfWeek.Friday] = new(new TimeOnly(10, 0), new TimeOnly(18, 0)),
            [DayOfWeek.Saturday] = new(new TimeOnly(10, 0), new TimeOnly(16, 0)),
            [DayOfWeek.Sunday] = new(new TimeOnly(12, 0), new TimeOnly(16, 0))
        };

        if (string.IsNullOrWhiteSpace(text))
        {
            return map;
        }

        var segments = SegmentSplitRegex().Split(text);
        var parsedAny = false;
        var customMap = new Dictionary<DayOfWeek, DailyHours?>();

        foreach (var raw in segments)
        {
            var seg = raw.Trim();
            if (string.IsNullOrWhiteSpace(seg)) continue;

            var days = ResolveDays(seg);
            if (days.Count == 0) continue;

            if (seg.Contains("stäng", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var d in days) customMap[d] = null;
                parsedAny = true;
                continue;
            }

            var match = TimeRangeRegex().Match(seg);
            if (match.Success &&
                TryParseTime(match.Groups[1].Value, out var open) &&
                TryParseTime(match.Groups[2].Value, out var close) &&
                close > open)
            {
                foreach (var d in days) customMap[d] = new DailyHours(open, close);
                parsedAny = true;
            }
        }

        if (!parsedAny)
        {
            return map;
        }

        foreach (var kvp in customMap)
        {
            map[kvp.Key] = kvp.Value;
        }

        return map;
    }

    private static List<DayOfWeek> ResolveDays(string segment)
    {
        var lower = segment.ToLowerInvariant();
        if (lower.Contains("vardag") || RangeRegex().IsMatch(lower))
        {
            if (lower.Contains("mån") && lower.Contains("fre"))
            {
                return [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];
            }
            if (lower.Contains("vardag"))
            {
                return [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];
            }
        }

        var days = new List<DayOfWeek>();
        if (lower.Contains("mån")) days.Add(DayOfWeek.Monday);
        if (lower.Contains("tis")) days.Add(DayOfWeek.Tuesday);
        if (lower.Contains("ons")) days.Add(DayOfWeek.Wednesday);
        if (lower.Contains("tor")) days.Add(DayOfWeek.Thursday);
        if (lower.Contains("fre")) days.Add(DayOfWeek.Friday);
        if (lower.Contains("lör")) days.Add(DayOfWeek.Saturday);
        if (lower.Contains("sön")) days.Add(DayOfWeek.Sunday);
        return days;
    }

    private static bool TryParseTime(string raw, out TimeOnly time)
    {
        var normalized = raw.Replace('.', ':');
        if (!normalized.Contains(':'))
        {
            normalized += ":00";
        }
        return TimeOnly.TryParseExact(normalized, ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out time);
    }

    private static string Capitalize(string s) =>
        string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0], SvCulture) + s[1..];

    [GeneratedRegex(@"[·|\r\n;/]+")]
    private static partial Regex SegmentSplitRegex();

    [GeneratedRegex(@"mån\w*\s*[-–]\s*fre")]
    private static partial Regex RangeRegex();

    [GeneratedRegex(@"(\d{1,2}(?:[:.]\d{2})?)\s*[-–]\s*(\d{1,2}(?:[:.]\d{2})?)")]
    private static partial Regex TimeRangeRegex();
}
