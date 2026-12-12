using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MvcBlog.Web.Data;
using MvcBlog.Web.IntegrationTests.Infrastructure;
using MvcBlog.Web.Models.Domain;
using Testcontainers.MsSql;

[assembly: AssemblyFixture(typeof(BlogAppFixture))]

namespace MvcBlog.Web.IntegrationTests.Infrastructure;

/// <summary>
/// One SQL Server container and one app instance for the whole test assembly. Tests create their own users and
/// posts with unique names, so they can share the database and run in parallel.
/// </summary>
public sealed class BlogAppFixture : IAsyncLifetime
{
    public const string SqlServerImage = "mcr.microsoft.com/mssql/server:2022-CU27-ubuntu-22.04";

    private readonly MsSqlContainer _sql = new MsSqlBuilder(SqlServerImage).Build();

    public string SuperAdminEmail { get; } = "superadmin@tests.local";

    // Generated per run: nothing in the repository is a usable credential.
    public string SuperAdminPassword { get; } = $"Sa!{Guid.NewGuid():N}";

    public BlogAppFactory Factory { get; private set; } = null!;

    public string ConnectionString => _sql.GetConnectionString();

    public async ValueTask InitializeAsync()
    {
        await _sql.StartAsync();
        Factory = CreateFactory();
        _ = Factory.Server; // Starts the app: migrations, roles and the SuperAdmin seed run here.
    }

    public async ValueTask DisposeAsync()
    {
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }

        await _sql.DisposeAsync();
    }

    /// <summary>A second app instance on the same database, with extra settings (e.g. another storage provider).</summary>
    public BlogAppFactory CreateFactory(IReadOnlyDictionary<string, string?>? settings = null)
    {
        var all = new Dictionary<string, string?>
        {
            ["Seed:SuperAdmin:Email"] = SuperAdminEmail,
            ["Seed:SuperAdmin:Password"] = SuperAdminPassword,
        };
        foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
        {
            all[key] = value;
        }

        return new BlogAppFactory(ConnectionString, all);
    }

    public HttpClient CreateClient() => CreateClient(Factory);

    public static HttpClient CreateClient(BlogAppFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, HandleCookies = true });

    /// <summary>Creates an account with the given roles and returns its user name, id, password and e-mail.</summary>
    public async Task<TestUser> CreateUserAsync(params string[] roles)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var name = $"user{Guid.NewGuid():N}"[..20];
        var password = $"Pw!{Guid.NewGuid():N}";
        var email = $"{name}@tests.local";
        var user = new IdentityUser { UserName = name, Email = email };

        (await userManager.CreateAsync(user, password)).Succeeded.ShouldBeTrue();
        if (roles.Length > 0)
        {
            (await userManager.AddToRolesAsync(user, roles)).Succeeded.ShouldBeTrue();
        }

        return new TestUser(name, Guid.Parse(user.Id), password, email);
    }

    /// <summary>A client signed in as a new user with the given roles.</summary>
    public async Task<(HttpClient Client, TestUser User)> SignInAsync(params string[] roles)
    {
        var user = await CreateUserAsync(roles);
        var client = CreateClient();
        await client.LoginAsync(user.UserName, user.Password);
        return (client, user);
    }

    public async Task<HttpClient> SignInAsSuperAdminAsync()
    {
        var client = CreateClient();
        await client.LoginAsync(SuperAdminEmail, SuperAdminPassword);
        return client;
    }

    /// <summary>Inserts a post directly, for tests that are not about creating posts.</summary>
    public async Task<BlogPost> CreatePostAsync(bool visible = true, string? heading = null)
    {
        var handle = $"post-{Guid.NewGuid():N}";
        var post = new BlogPost
        {
            Heading = heading ?? $"Heading {handle}",
            PageTitle = "Page title",
            Content = "<p>Body</p>",
            ShortDescription = "Short description",
            UrlHandle = handle,
            PublishedDate = DateTime.UtcNow.Date,
            Author = "Tester",
            Visible = visible,
        };

        await WithDbAsync(async db =>
        {
            db.BlogPosts.Add(post);
            await db.SaveChangesAsync();
        });
        return post;
    }

    public async Task WithDbAsync(Func<BlogDbContext, Task> action)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        await action(scope.ServiceProvider.GetRequiredService<BlogDbContext>());
    }

    public async Task<T> QueryDbAsync<T>(Func<BlogDbContext, Task<T>> query)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<BlogDbContext>();
        db.ChangeTracker.QueryTrackingBehavior = QueryTrackingBehavior.NoTracking;
        return await query(db);
    }
}

public sealed record TestUser(string UserName, Guid Id, string Password, string Email);
