using System.ComponentModel.DataAnnotations;

namespace SalongZodiak.Data;

public class Category
{
    public int Id { get; set; }

    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(140)]
    public string Slug { get; set; } = string.Empty;

    [MaxLength(500)]
    public string Description { get; set; } = string.Empty;

    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public List<Product> Products { get; set; } = [];
}

public class Product
{
    public int Id { get; set; }

    [MaxLength(160)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(180)]
    public string Slug { get; set; } = string.Empty;

    [MaxLength(100)]
    public string Brand { get; set; } = string.Empty;

    [MaxLength(260)]
    public string ShortDescription { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    /// <summary>Current selling price in whole SEK.</summary>
    public int PriceSek { get; set; }

    /// <summary>Optional original price in whole SEK when the product is on campaign/sale.</summary>
    public int? CompareAtPriceSek { get; set; }

    [MaxLength(500)]
    public string ImageUrl { get; set; } = string.Empty;

    [MaxLength(60)]
    public string VolumeText { get; set; } = string.Empty;

    [MaxLength(60)]
    public string Sku { get; set; } = string.Empty;

    public int StockQuantity { get; set; } = 10;
    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public bool IsOnSale => CompareAtPriceSek.HasValue && CompareAtPriceSek.Value > PriceSek;

    public int DiscountPercent => IsOnSale
        ? (int)Math.Round((1.0 - (double)PriceSek / CompareAtPriceSek!.Value) * 100)
        : 0;
}

public enum CampaignTheme
{
    Obsidian = 0,
    Alabaster = 1,
    Sand = 2
}

public class Campaign
{
    public int Id { get; set; }

    [MaxLength(160)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(220)]
    public string Subtitle { get; set; } = string.Empty;

    [MaxLength(80)]
    public string BadgeText { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    [MaxLength(500)]
    public string ImageUrl { get; set; } = string.Empty;

    [MaxLength(80)]
    public string CtaText { get; set; } = "Utforska kampanjen";

    [MaxLength(300)]
    public string CtaUrl { get; set; } = "/butik";

    public int? DiscountPercent { get; set; }
    public DateTime? StartsAtUtc { get; set; }
    public DateTime? EndsAtUtc { get; set; }
    public bool IsActive { get; set; } = true;
    public bool ShowOnHomePage { get; set; } = true;
    public int DisplayOrder { get; set; }
    public CampaignTheme Theme { get; set; } = CampaignTheme.Obsidian;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public bool IsCurrentlyLive(DateTime utcNow) =>
        IsActive
        && (!StartsAtUtc.HasValue || StartsAtUtc.Value <= utcNow)
        && (!EndsAtUtc.HasValue || EndsAtUtc.Value >= utcNow);
}

public class SiteContent
{
    public int Id { get; set; } = 1;

    [MaxLength(220)]
    public string AnnouncementBarText { get; set; } = "Beställ online & hämta i salongen (0 kr) · Vågengallerian, Nygatan 32 i Örebro";

    [MaxLength(180)]
    public string HeroTitle { get; set; } = "Professionell hårvård, utvald av våra frisörer.";

    [MaxLength(400)]
    public string HeroSubtitle { get; set; } = "Noggrant utvalda salongsprodukter från Zodiak Hair & Shop i centrala Örebro — för friskt hår varje dag.";

    [MaxLength(80)]
    public string HeroCtaText { get; set; } = "Utforska butiken";

    [MaxLength(160)]
    public string AboutTitle { get; set; } = "Zodiak Hair & Shop sedan 1994";

    public string AboutText { get; set; } = "På Zodiak Hair & Shop arbetar kreativa och lyhörda frisörer. Välkommen in till oss i Vågengallerian i centrala Örebro för drop-in, tidsbokning eller personlig rådgivning kring din hårvård.";

    [MaxLength(200)]
    public string SalonAddress { get; set; } = "Nygatan 32 (Vågengallerian), 702 11 Örebro";

    [MaxLength(100)]
    public string SalonPhone { get; set; } = "019-12 95 00 / 019-611 41 50";

    [MaxLength(160)]
    public string SalonEmail { get; set; } = "zodiakhairteam@gmail.com";

    [MaxLength(300)]
    public string OpeningHours { get; set; } = "Mån–Fre 10:00–18:00 · Lör 10:00–16:00 · Sön 12:00–16:00";

    [MaxLength(300)]
    public string BookingUrl { get; set; } = "https://www.bokadirekt.se/places/zodiak-38638";

    [MaxLength(300)]
    public string InstagramUrl { get; set; } = "https://www.instagram.com/";

    public int FreeShippingThresholdSek { get; set; } = 499;
    public int ShippingFeeSek { get; set; } = 49;
}

public enum OrderStatus
{
    PendingPayment = 0,
    Paid = 1,
    Shipped = 2,
    Completed = 3,
    Expired = 4,
    Failed = 5,
    Cancelled = 6
}

public enum DeliveryMethod
{
    Pickup = 0,
    Shipping = 1
}

public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();

    [MaxLength(40)]
    public string OrderNumber { get; set; } = string.Empty;

    public OrderStatus Status { get; set; } = OrderStatus.PendingPayment;
    public DeliveryMethod DeliveryMethod { get; set; } = DeliveryMethod.Shipping;

    [MaxLength(160)]
    public string CustomerName { get; set; } = string.Empty;

    [MaxLength(180)]
    public string CustomerEmail { get; set; } = string.Empty;

    [MaxLength(50)]
    public string CustomerPhone { get; set; } = string.Empty;

    [MaxLength(240)]
    public string ShippingAddress { get; set; } = string.Empty;

    [MaxLength(20)]
    public string PostalCode { get; set; } = string.Empty;

    [MaxLength(100)]
    public string City { get; set; } = string.Empty;

    [MaxLength(500)]
    public string CustomerNote { get; set; } = string.Empty;

    public int SubtotalSek { get; set; }
    public int ShippingSek { get; set; }
    public int TotalSek { get; set; }

    [MaxLength(10)]
    public string Currency { get; set; } = "sek";

    [MaxLength(200)]
    public string? StripeSessionId { get; set; }

    [MaxLength(200)]
    public string? StripePaymentIntentId { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAtUtc { get; set; }

    public DateOnly? PickupDate { get; set; }

    [MaxLength(40)]
    public string PickupSlot { get; set; } = string.Empty;

    [MaxLength(120)]
    public string PlacementNote { get; set; } = string.Empty;

    public DateTime? PackedAtUtc { get; set; }

    public List<OrderItem> Items { get; set; } = [];
}

public class OrderItem
{
    public int Id { get; set; }
    public Guid OrderId { get; set; }
    public Order? Order { get; set; }

    public int? ProductId { get; set; }

    [MaxLength(180)]
    public string ProductName { get; set; } = string.Empty;

    [MaxLength(60)]
    public string VolumeText { get; set; } = string.Empty;

    public int UnitPriceSek { get; set; }
    public int Quantity { get; set; }
}

public class AdminUser
{
    public int Id { get; set; }

    [MaxLength(180)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(120)]
    public string DisplayName { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
