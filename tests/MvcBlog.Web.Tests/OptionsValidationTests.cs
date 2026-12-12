using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using MvcBlog.Web.Configuration;
using MvcBlog.Web.Storage;

namespace MvcBlog.Web.Tests;

public class OptionsValidationTests
{
    private static ServiceProvider Build(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddSingleton<IConfiguration>(configuration);
        services.AddBlogOptions(configuration);
        services.AddImageStorage(configuration);
        return services.BuildServiceProvider();
    }

    [Fact]
    public void A_missing_connection_string_is_reported_by_name()
    {
        using var provider = Build([]);

        var error = Should.Throw<OptionsValidationException>(() => provider.GetRequiredService<IOptions<DatabaseOptions>>().Value);
        error.Message.ShouldContain("ConnectionStrings:BlogDb is not set");
    }

    [Fact]
    public void A_super_admin_email_without_a_password_is_rejected()
    {
        using var provider = Build(new() { ["Seed:SuperAdmin:Email"] = "admin@example.com" });

        var error = Should.Throw<OptionsValidationException>(() => provider.GetRequiredService<IOptions<SeedOptions>>().Value);
        error.Message.ShouldContain("Seed:SuperAdmin:Password is required");
    }

    [Fact]
    public void An_invalid_super_admin_email_is_rejected()
    {
        using var provider = Build(new()
        {
            ["Seed:SuperAdmin:Email"] = "not-an-email",
            ["Seed:SuperAdmin:Password"] = "Any!Pass1",
        });

        var error = Should.Throw<OptionsValidationException>(() => provider.GetRequiredService<IOptions<SeedOptions>>().Value);
        error.Message.ShouldContain("Seed:SuperAdmin:Email is not a valid e-mail address.");
    }

    [Fact]
    public void An_empty_super_admin_email_means_no_seed()
    {
        using var provider = Build(new() { ["Seed:SuperAdmin:Email"] = "", ["Seed:SuperAdmin:Password"] = "" });

        provider.GetRequiredService<IOptions<SeedOptions>>().Value.SuperAdmin.IsConfigured.ShouldBeFalse();
    }

    [Fact]
    public void No_super_admin_is_seeded_by_default()
    {
        using var provider = Build([]);

        provider.GetRequiredService<IOptions<SeedOptions>>().Value.SuperAdmin.IsConfigured.ShouldBeFalse();
    }

    [Fact]
    public void Azure_blob_storage_needs_an_endpoint()
    {
        using var provider = Build(new() { ["Storage:Provider"] = "AzureBlob" });

        var error = Should.Throw<OptionsValidationException>(() => provider.GetRequiredService<IOptions<StorageOptions>>().Value);
        error.Message.ShouldContain("Storage:AzureBlob:ServiceUri or Storage:AzureBlob:ConnectionString is required");
    }

    [Fact]
    public void The_upload_limit_has_a_ceiling()
    {
        using var provider = Build(new() { ["Storage:MaxUploadBytes"] = "104857600" });

        Should.Throw<OptionsValidationException>(() => provider.GetRequiredService<IOptions<StorageOptions>>().Value);
    }

    [Fact]
    public void An_invalid_blob_container_name_is_rejected()
    {
        using var provider = Build(new()
        {
            ["Storage:Provider"] = "AzureBlob",
            ["Storage:AzureBlob:ServiceUri"] = "https://example.blob.core.windows.net",
            ["Storage:AzureBlob:ContainerName"] = "Images_2026",
        });

        var error = Should.Throw<OptionsValidationException>(() => provider.GetRequiredService<IOptions<StorageOptions>>().Value);
        error.Message.ShouldContain("Not a valid blob container name.");
    }

    [Fact]
    public void An_empty_upload_folder_is_rejected()
    {
        using var provider = Build(new() { ["Storage:LocalDisk:RootPath"] = "" });

        var error = Should.Throw<OptionsValidationException>(() => provider.GetRequiredService<IOptions<StorageOptions>>().Value);
        error.Message.ShouldContain("RootPath");
    }

    [Fact]
    public void Local_disk_is_the_default_provider()
    {
        using var provider = Build(new() { ["ConnectionStrings:BlogDb"] = "Server=x" });

        provider.GetRequiredService<IOptions<StorageOptions>>().Value.Provider.ShouldBe(StorageProvider.LocalDisk);
    }
}
