using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace MvcBlog.Web.IntegrationTests.Infrastructure;

/// <summary>Runs the real app (real Program.cs) in memory against the SQL Server container.</summary>
public sealed class BlogAppFactory(string connectionString, IReadOnlyDictionary<string, string?> settings) : WebApplicationFactory<Program>
{
    /// <summary>Upload limit used by the tests, small enough to test the size check cheaply.</summary>
    public const int MaxUploadBytes = 64 * 1024;

    public string UploadsPath { get; } = Path.Combine(Path.GetTempPath(), "mvcblog-tests", Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Not Development: the app must behave as deployed (error pages, no developer exception page).
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:BlogDb", connectionString);
        builder.UseSetting("Database:MigrateOnStartup", "true");
        builder.UseSetting("Storage:Provider", "LocalDisk");
        builder.UseSetting("Storage:LocalDisk:RootPath", UploadsPath);
        builder.UseSetting("Storage:MaxUploadBytes", MaxUploadBytes.ToString(System.Globalization.CultureInfo.InvariantCulture));
        // Keep test output readable: the unique-index tests cause expected database errors, and TestServer
        // cannot apply request size limits (the upload test checks the app-level limit instead).
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        builder.UseSetting("Logging:LogLevel:Microsoft.EntityFrameworkCore", "Critical");
        builder.UseSetting("Logging:LogLevel:Microsoft.EntityFrameworkCore.Database.Command", "Critical");
        builder.UseSetting("Logging:LogLevel:Microsoft.AspNetCore", "Error");
        foreach (var (key, value) in settings)
        {
            builder.UseSetting(key, value);
        }
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(UploadsPath))
        {
            Directory.Delete(UploadsPath, recursive: true);
        }
    }
}
