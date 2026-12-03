namespace SalongZodiak.Services;

public class StripeOptions
{
    public const string SectionName = "Stripe";

    /// <summary>Stripe secret key (sk_test_... or sk_live_...). Env: Stripe__SecretKey</summary>
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>Stripe webhook signing secret (whsec_...). Env: Stripe__WebhookSecret</summary>
    public string WebhookSecret { get; set; } = string.Empty;

    /// <summary>Optional Stripe Connect account id (acct_...). Leave empty for direct account. Env: Stripe__ConnectedAccountId</summary>
    public string ConnectedAccountId { get; set; } = string.Empty;

    /// <summary>Optional platform application fee in basis points (100 = 1%) when using ConnectedAccountId. Env: Stripe__ApplicationFeeBps</summary>
    public int ApplicationFeeBps { get; set; }
}

public class ImageStorageOptions
{
    public const string SectionName = "ImageStorage";

    public string RootPath { get; set; } = "uploads";
    public string PublicBasePath { get; set; } = "/uploads";
    public long MaxUploadBytes { get; set; } = 5 * 1024 * 1024;
}

public class AdminOptions
{
    public const string SectionName = "Admin";

    public string Email { get; set; } = "admin@salongzodiak.se";
    public string Password { get; set; } = "ChangeMe123!";
    public string DisplayName { get; set; } = "Zodiak Admin";
}

public class SiteOptions
{
    public const string SectionName = "Site";

    public string PublicBaseUrl { get; set; } = string.Empty;
}
