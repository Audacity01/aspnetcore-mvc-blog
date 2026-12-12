namespace MvcBlog.Web.Authorization;

/// <summary>The three Identity roles the blog uses. Seeded at startup by <see cref="Data.DatabaseInitializer"/>.</summary>
public static class RoleNames
{
    /// <summary>Manages users and can grant the Admin role.</summary>
    public const string SuperAdmin = "SuperAdmin";

    /// <summary>Writes posts and manages tags.</summary>
    public const string Admin = "Admin";

    /// <summary>Every registered account: can comment and like.</summary>
    public const string User = "User";

    public static readonly IReadOnlyList<string> All = [SuperAdmin, Admin, User];
}
