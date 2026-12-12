using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using MvcBlog.Web.Authorization;
using MvcBlog.Web.Configuration;

namespace MvcBlog.Web.Data;

/// <summary>
/// Startup work that has to happen before the first request: optional migrations, the three roles and the
/// first SuperAdmin. Everything is idempotent, so it runs on every start.
/// </summary>
public static partial class DatabaseInitializer
{
    public static async Task InitializeAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DatabaseInitializer));

        if (provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.MigrateOnStartup)
        {
            await provider.GetRequiredService<AuthDbContext>().Database.MigrateAsync(cancellationToken);
            await provider.GetRequiredService<BlogDbContext>().Database.MigrateAsync(cancellationToken);
            LogMigrated(logger);
        }

        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                ThrowIfFailed(await roleManager.CreateAsync(new IdentityRole(role)), $"create role {role}");
            }
        }

        var seed = provider.GetRequiredService<IOptions<SeedOptions>>().Value.SuperAdmin;
        if (!seed.IsConfigured)
        {
            LogNoSuperAdmin(logger);
            return;
        }

        var userManager = provider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await userManager.FindByEmailAsync(seed.Email!);
        if (user is null)
        {
            user = new IdentityUser { UserName = seed.Email, Email = seed.Email, EmailConfirmed = true };
            ThrowIfFailed(await userManager.CreateAsync(user, seed.Password!), "create the SuperAdmin account");
            LogSuperAdminCreated(logger);
        }
        else if (!await userManager.IsInRoleAsync(user, RoleNames.SuperAdmin)
            && !await userManager.CheckPasswordAsync(user, seed.Password!))
        {
            // Registration is open and e-mail addresses are not confirmed, so anyone can register the seed e-mail
            // first. Promote an existing account only when it has the configured password.
            LogSuperAdminNotPromoted(logger);
            return;
        }

        var missingRoles = new List<string>();
        foreach (var role in RoleNames.All)
        {
            if (!await userManager.IsInRoleAsync(user, role))
            {
                missingRoles.Add(role);
            }
        }

        if (missingRoles.Count > 0)
        {
            ThrowIfFailed(await userManager.AddToRolesAsync(user, missingRoles), "assign the SuperAdmin roles");
        }
    }

    private static void ThrowIfFailed(IdentityResult result, string action)
    {
        if (!result.Succeeded)
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Could not {action}: {errors}");
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Database schema is up to date (pending EF Core migrations, if any, were applied)")]
    private static partial void LogMigrated(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Seed:SuperAdmin:Email is not set, so no SuperAdmin account was created")]
    private static partial void LogNoSuperAdmin(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Created the SuperAdmin account from configuration")]
    private static partial void LogSuperAdminCreated(ILogger logger);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "An account with the Seed:SuperAdmin:Email address already exists but its password is not Seed:SuperAdmin:Password, so it was not made SuperAdmin")]
    private static partial void LogSuperAdminNotPromoted(ILogger logger);
}
