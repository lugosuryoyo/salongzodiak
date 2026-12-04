using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SalongZodiak.Services;

namespace SalongZodiak.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var adminOptions = scope.ServiceProvider.GetRequiredService<IOptions<AdminOptions>>().Value;
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<AdminUser>>();

        await db.Database.EnsureCreatedAsync();
        await EnsureOrderPackingColumnsAsync(db);

        var existingSite = await db.SiteContents.FirstOrDefaultAsync();
        if (existingSite is null)
        {
            db.SiteContents.Add(new SiteContent { Id = 1 });
            await db.SaveChangesAsync();
        }
        else
        {
            var updated = false;
            if (existingSite.OpeningHours == "Mån–Fre 09:00–18:00 · Lör 09:00–15:00 · Sön Stängt")
            {
                existingSite.OpeningHours = "Mån–Fre 10:00–18:00 · Lör 10:00–16:00 · Sön 12:00–16:00";
                updated = true;
            }
            if (existingSite.AnnouncementBarText.Contains("Fri frakt", StringComparison.OrdinalIgnoreCase))
            {
                existingSite.AnnouncementBarText = "Beställ online & hämta i salongen (0 kr) · Vågengallerian, Nygatan 32 i Örebro";
                updated = true;
            }
            if (updated)
            {
                await db.SaveChangesAsync();
            }
        }

        if (!await db.AdminUsers.AnyAsync())
        {
            var admin = new AdminUser
            {
                Email = adminOptions.Email.Trim().ToLowerInvariant(),
                DisplayName = adminOptions.DisplayName,
                IsActive = true
            };
            admin.PasswordHash = hasher.HashPassword(admin, adminOptions.Password);
            db.AdminUsers.Add(admin);
            await db.SaveChangesAsync();
        }

        if (!await db.Categories.AnyAsync())
        {
            var categories = new List<Category>
            {
                new() { Name = "Schampo & Balsam", Slug = "schampo-balsam", Description = "Skonsam rengöring och djup återfuktning i salongskvalitet.", DisplayOrder = 1 },
                new() { Name = "Hårinpackning & Kur", Slug = "harinpackning-kur", Description = "Intensiv näring och reparation för torrt och färgat hår.", DisplayOrder = 2 },
                new() { Name = "Styling & Finish", Slug = "styling-finish", Description = "Textur, volym och stadga utan att tynga ner.", DisplayOrder = 3 },
                new() { Name = "Hårolja & Värmeskydd", Slug = "harolja-varmeskydd", Description = "Glans och skydd upp till 230°C vid föning och styling.", DisplayOrder = 4 }
            };
            db.Categories.AddRange(categories);
            await db.SaveChangesAsync();

            var catMap = categories.ToDictionary(c => c.Slug, c => c.Id);

            db.Products.AddRange(
                new Product
                {
                    Name = "Nordic Moisture Shampoo",
                    Slug = "nordic-moisture-shampoo",
                    Brand = "Zodiak Studio",
                    CategoryId = catMap["schampo-balsam"],
                    ShortDescription = "Sulfatfritt fuktschampo för mjukt och följsamt hår.",
                    Description = "Ett skonsamt, sulfatfritt schampo berikat med nordiskt havreextrakt och provitamin B5. Rengör milt utan att torka ut hårbotten och lämnar håret lätt, luftigt och naturligt glansigt.",
                    PriceSek = 249,
                    CompareAtPriceSek = 299,
                    VolumeText = "250 ml",
                    Sku = "ZDK-SH-001",
                    ImageUrl = "/images/product-shampoo.svg",
                    StockQuantity = 24,
                    IsFeatured = true,
                    DisplayOrder = 1
                },
                new Product
                {
                    Name = "Silk Repair Conditioner",
                    Slug = "silk-repair-conditioner",
                    Brand = "Zodiak Studio",
                    CategoryId = catMap["schampo-balsam"],
                    ShortDescription = "Utredande balsam som sluter hårstrået och ger glans.",
                    Description = "Vårdande salongsbalsam med vegetabiliska proteiner som stärker skadat och kemiskt behandlat hår. Motverkar frissighet och gör håret silkeslent utan att kännas tungt.",
                    PriceSek = 259,
                    CompareAtPriceSek = 319,
                    VolumeText = "250 ml",
                    Sku = "ZDK-CD-002",
                    ImageUrl = "/images/product-conditioner.svg",
                    StockQuantity = 18,
                    IsFeatured = true,
                    DisplayOrder = 2
                },
                new Product
                {
                    Name = "Deep Restore Hair Mask",
                    Slug = "deep-restore-hair-mask",
                    Brand = "Zodiak Studio",
                    CategoryId = catMap["harinpackning-kur"],
                    ShortDescription = "Intensiv 5-minuters inpackning för torrt och skadat hår.",
                    Description = "Rik och krämig hårinpackning med arganolja och sheasmör som bygger upp elasticitet och fuktbalans på djupet. Perfekt 1–2 gånger i veckan för ett spänstigt resultat.",
                    PriceSek = 329,
                    CompareAtPriceSek = 399,
                    VolumeText = "200 ml",
                    Sku = "ZDK-MK-003",
                    ImageUrl = "/images/product-mask.svg",
                    StockQuantity = 14,
                    IsFeatured = true,
                    DisplayOrder = 3
                },
                new Product
                {
                    Name = "Matte Texture Clay",
                    Slug = "matte-texture-clay",
                    Brand = "Zodiak Men & Unisex",
                    CategoryId = catMap["styling-finish"],
                    ShortDescription = "Matt stylinglera med flexibel stadga och naturlig finish.",
                    Description = "Lättarbetad stylinglera som ger direkt struktur, separation och matt finish. Tvättas enkelt ur med vanligt schampo och passar både korta och medellånga frisyrer.",
                    PriceSek = 239,
                    VolumeText = "100 ml",
                    Sku = "ZDK-ST-004",
                    ImageUrl = "/images/product-clay.svg",
                    StockQuantity = 30,
                    IsFeatured = true,
                    DisplayOrder = 4
                },
                new Product
                {
                    Name = "Thermal Shield Mist 230°",
                    Slug = "thermal-shield-mist",
                    Brand = "Zodiak Studio",
                    CategoryId = catMap["harolja-varmeskydd"],
                    ShortDescription = "Ultralätt värmeskyddsspray för fön, plattång och locktång.",
                    Description = "Skyddar håret effektivt mot värme upp till 230°C samtidigt som den bevarar färgen och motverkar kluvna toppar. Lämnar ingen klibbig känsla.",
                    PriceSek = 269,
                    VolumeText = "150 ml",
                    Sku = "ZDK-HS-005",
                    ImageUrl = "/images/product-mist.svg",
                    StockQuantity = 22,
                    IsFeatured = false,
                    DisplayOrder = 5
                },
                new Product
                {
                    Name = "Pure Botanical Hair Oil",
                    Slug = "pure-botanical-hair-oil",
                    Brand = "Zodiak Studio",
                    CategoryId = catMap["harolja-varmeskydd"],
                    ShortDescription = "Fjäderlätt hårolja som ger spegelblank lyster.",
                    Description = "Snabbabsorberande olja med kallpressad jojoba och camelia. Tämjer flygiga hårstrån och ger omedelbar glans i både fuktigt och torrt hår.",
                    PriceSek = 349,
                    CompareAtPriceSek = 419,
                    VolumeText = "100 ml",
                    Sku = "ZDK-OL-006",
                    ImageUrl = "/images/product-oil.svg",
                    StockQuantity = 16,
                    IsFeatured = true,
                    DisplayOrder = 6
                }
            );
            await db.SaveChangesAsync();
        }

        if (!await db.Campaigns.AnyAsync())
        {
            db.Campaigns.AddRange(
                new Campaign
                {
                    Title = "Vinterkampanj: 20% på fukt & reparation",
                    Subtitle = "Ge håret ny lyster under kalla dagar",
                    BadgeText = "KAMPANJ · UPP TILL 20%",
                    Description = "Under vår säsongskampanj får du nedsatt pris på utvalda schampon, balsam och djupverkande inpackningar. Beställ online och hämta kostnadsfritt hos oss i Vågengallerian.",
                    CtaText = "Shoppa kampanjen",
                    CtaUrl = "/butik?kampanj=true",
                    DiscountPercent = 20,
                    IsActive = true,
                    ShowOnHomePage = true,
                    DisplayOrder = 1,
                    Theme = CampaignTheme.Obsidian
                },
                new Campaign
                {
                    Title = "Hämta i salongen — alltid 0 kr frakt",
                    Subtitle = "Beställ online och hämta på Nygatan 32 i Örebro",
                    BadgeText = "CLICK & COLLECT",
                    Description = "Vill du få dina produkter samma dag? Välj \"Hämta i salong\" i kassan så packar vi din beställning direkt i Vågengallerian.",
                    CtaText = "Se alla produkter",
                    CtaUrl = "/butik",
                    IsActive = true,
                    ShowOnHomePage = true,
                    DisplayOrder = 2,
                    Theme = CampaignTheme.Sand
                }
            );
            await db.SaveChangesAsync();
        }
    }

    private static async Task EnsureOrderPackingColumnsAsync(AppDbContext db)
    {
        var provider = db.Database.ProviderName ?? string.Empty;
        if (provider.Contains("Npgsql", StringComparison.OrdinalIgnoreCase))
        {
            await db.Database.ExecuteSqlRawAsync("""
                ALTER TABLE "Orders" ADD COLUMN IF NOT EXISTS "PickupDate" date NULL;
                ALTER TABLE "Orders" ADD COLUMN IF NOT EXISTS "PickupSlot" character varying(40) NOT NULL DEFAULT '';
                ALTER TABLE "Orders" ADD COLUMN IF NOT EXISTS "PlacementNote" character varying(120) NOT NULL DEFAULT '';
                ALTER TABLE "Orders" ADD COLUMN IF NOT EXISTS "PackedAtUtc" timestamp with time zone NULL;
                """);
            return;
        }

        if (provider.Contains("Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            var statements = new[]
            {
                "ALTER TABLE \"Orders\" ADD COLUMN \"PickupDate\" TEXT NULL;",
                "ALTER TABLE \"Orders\" ADD COLUMN \"PickupSlot\" TEXT NOT NULL DEFAULT '';",
                "ALTER TABLE \"Orders\" ADD COLUMN \"PlacementNote\" TEXT NOT NULL DEFAULT '';",
                "ALTER TABLE \"Orders\" ADD COLUMN \"PackedAtUtc\" TEXT NULL;"
            };

            foreach (var sql in statements)
            {
                try
                {
                    await db.Database.ExecuteSqlRawAsync(sql);
                }
                catch
                {
                    // Column already exists in SQLite
                }
            }
        }
    }
}
