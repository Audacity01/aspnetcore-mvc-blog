using System.ComponentModel.DataAnnotations;

namespace MvcBlog.Web.Configuration;

public static class OptionsServiceCollectionExtensions
{
    /// <summary>
    /// Binds and validates the database and seed settings. Validation runs at startup (ValidateOnStart), so a
    /// missing connection string or a half-configured admin seed stops the app with a clear message.
    /// </summary>
    public static IServiceCollection AddBlogOptions(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .Configure<IConfiguration>((options, config) =>
            {
                config.GetSection(DatabaseOptions.SectionName).Bind(options);
                options.ConnectionString = config.GetConnectionString(DatabaseOptions.ConnectionStringName);
            })
            .Validate(
                options => !string.IsNullOrWhiteSpace(options.ConnectionString),
                $"ConnectionStrings:{DatabaseOptions.ConnectionStringName} is not set. See the Configuration section of the README.")
            .ValidateOnStart();

        services.AddOptions<SeedOptions>()
            .Bind(configuration.GetSection(SeedOptions.SectionName))
            // An empty e-mail means "no seed" (appsettings.json ships it empty), so [EmailAddress] would reject it.
            .Validate(
                options => !options.SuperAdmin.IsConfigured || new EmailAddressAttribute().IsValid(options.SuperAdmin.Email),
                "Seed:SuperAdmin:Email is not a valid e-mail address.")
            .Validate(
                options => !options.SuperAdmin.IsConfigured || !string.IsNullOrWhiteSpace(options.SuperAdmin.Password),
                "Seed:SuperAdmin:Password is required when Seed:SuperAdmin:Email is set.")
            .ValidateOnStart();

        return services;
    }
}
