namespace MvcBlog.Web.Configuration;

/// <summary>Database settings: <c>ConnectionStrings:BlogDb</c> plus the <c>Database</c> section.</summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";
    public const string ConnectionStringName = "BlogDb";

    /// <summary>
    /// SQL Server or Azure SQL connection string. Locally it comes from user-secrets or an environment variable;
    /// on Azure it uses <c>Authentication=Active Directory Default</c>, so it holds no password.
    /// </summary>
    public string? ConnectionString { get; set; }

    /// <summary>Apply pending EF Core migrations when the app starts (local and container runs).</summary>
    public bool MigrateOnStartup { get; set; }
}
