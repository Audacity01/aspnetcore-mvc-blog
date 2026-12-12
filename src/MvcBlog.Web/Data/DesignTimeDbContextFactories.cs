using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace MvcBlog.Web.Data;

// Used only by `dotnet ef` to create migrations. The connection string is a placeholder: generating a migration
// never connects, and `dotnet ef database update` takes the real one from --connection.
internal static class DesignTime
{
    public const string PlaceholderConnectionString = "Server=localhost;Database=MvcBlog;Integrated Security=true;TrustServerCertificate=true";
}

internal sealed class BlogDbContextDesignTimeFactory : IDesignTimeDbContextFactory<BlogDbContext>
{
    public BlogDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<BlogDbContext>().UseSqlServer(DesignTime.PlaceholderConnectionString).Options);
}

internal sealed class AuthDbContextDesignTimeFactory : IDesignTimeDbContextFactory<AuthDbContext>
{
    public AuthDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<AuthDbContext>().UseSqlServer(DesignTime.PlaceholderConnectionString).Options);
}
