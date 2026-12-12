namespace MvcBlog.Web.Configuration;

/// <summary>
/// The first SuperAdmin account, created at startup if it does not exist yet. There is no default: when
/// <c>Seed:SuperAdmin:Email</c> is empty no account is created.
/// </summary>
public sealed class SeedOptions
{
    public const string SectionName = "Seed";

    public SuperAdminSeed SuperAdmin { get; set; } = new();

    public sealed class SuperAdminSeed
    {
        public string? Email { get; set; }

        public string? Password { get; set; }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(Email);
    }
}
