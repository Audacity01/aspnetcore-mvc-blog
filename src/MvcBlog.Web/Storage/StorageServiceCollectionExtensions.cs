using Microsoft.Extensions.Options;
using MvcBlog.Web.Configuration;

namespace MvcBlog.Web.Storage;

public static class StorageServiceCollectionExtensions
{
    /// <summary>Registers <see cref="IImageStorage"/> for the provider named in <c>Storage:Provider</c>.</summary>
    public static IServiceCollection AddImageStorage(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<StorageOptions>()
            .Bind(configuration.GetSection(StorageOptions.SectionName))
            .ValidateDataAnnotations()
            .Validate(
                o => o.Provider != StorageProvider.AzureBlob
                    || o.AzureBlob.ServiceUri is not null
                    || !string.IsNullOrWhiteSpace(o.AzureBlob.ConnectionString),
                "Storage:AzureBlob:ServiceUri or Storage:AzureBlob:ConnectionString is required when Storage:Provider is AzureBlob.")
            .ValidateOnStart();

        // Resolved at runtime, so any configuration source (tests, env vars, App Service settings) can pick the provider.
        services.AddSingleton<IImageStorage>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<StorageOptions>>();
            return options.Value.Provider switch
            {
                StorageProvider.AzureBlob => new AzureBlobImageStorage(options),
                _ => new LocalDiskImageStorage(options, sp.GetRequiredService<IHostEnvironment>()),
            };
        });

        return services;
    }
}
