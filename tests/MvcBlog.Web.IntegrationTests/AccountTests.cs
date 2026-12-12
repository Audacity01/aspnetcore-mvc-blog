using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using MvcBlog.Web.Authorization;
using MvcBlog.Web.IntegrationTests.Infrastructure;

namespace MvcBlog.Web.IntegrationTests;

public class AccountTests(BlogAppFixture app)
{
    private static (string Key, string Value)[] RegisterForm(string name, string password) =>
    [
        ("Username", name),
        ("Email", $"{name}@tests.local"),
        ("Password", password),
        ("ConfirmPassword", password),
    ];

    [Fact]
    public async Task Registering_creates_a_signed_in_reader()
    {
        var name = $"new{Guid.NewGuid():N}"[..16];
        using var client = app.CreateClient();

        using var response = await client.PostFormAsync("/Account/Register", RegisterForm(name, "Reader!Pass1"));

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.LocationPath().ShouldBe("/");
        (await client.GetStringAsync("/", TestContext.Current.CancellationToken)).ShouldContain(name);

        await using var scope = app.Factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await users.FindByNameAsync(name);
        user.ShouldNotBeNull();
        (await users.GetRolesAsync(user)).ShouldBe([RoleNames.User]);
    }

    [Fact]
    public async Task Identity_errors_are_shown_on_the_form()
    {
        var existing = await app.CreateUserAsync(RoleNames.User);
        using var client = app.CreateClient();

        using var response = await client.PostFormAsync("/Account/Register", RegisterForm(existing.UserName, "Reader!Pass1"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldContain("is already taken");
    }

    [Fact]
    public async Task Weak_passwords_are_rejected()
    {
        using var client = app.CreateClient();

        using var response = await client.PostFormAsync("/Account/Register", RegisterForm($"weak{Guid.NewGuid():N}"[..16], "password1"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldContain("Passwords must have at least one");
    }

    [Fact]
    public async Task A_wrong_password_shows_an_error_and_does_not_sign_in()
    {
        var user = await app.CreateUserAsync(RoleNames.User);
        using var client = app.CreateClient();

        using var response = await client.PostFormAsync("/Account/Login", ("Username", user.UserName), ("Password", "Wrong!Pass1"));

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldContain("Invalid username or password.");
    }

    [Fact]
    public async Task Logout_signs_the_user_out()
    {
        var (client, user) = await app.SignInAsync(RoleNames.User);
        using (client)
        {
            using var response = await client.PostFormAsync("/", "/Account/Logout", []);

            response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
            (await client.GetStringAsync("/", TestContext.Current.CancellationToken)).ShouldNotContain(user.UserName);
        }
    }

    [Fact]
    public async Task The_super_admin_is_seeded_from_configuration_with_every_role()
    {
        await using var scope = app.Factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        var superAdmin = await users.FindByEmailAsync(app.SuperAdminEmail);

        superAdmin.ShouldNotBeNull();
        (await users.GetRolesAsync(superAdmin)).Order().ShouldBe([RoleNames.Admin, RoleNames.SuperAdmin, RoleNames.User]);
    }

    [Fact]
    public async Task A_registered_account_with_the_seed_email_is_not_made_super_admin()
    {
        // Someone registered the address the operator later configures as Seed:SuperAdmin:Email.
        var squatter = await app.CreateUserAsync(RoleNames.User);

        await StartWithSeedAsync(squatter.Email, $"Seed!{Guid.NewGuid():N}");

        (await GetRolesAsync(squatter.UserName)).ShouldBe([RoleNames.User]);
    }

    [Fact]
    public async Task An_existing_account_with_the_seed_password_is_made_super_admin()
    {
        var owner = await app.CreateUserAsync(RoleNames.User);

        await StartWithSeedAsync(owner.Email, owner.Password);

        (await GetRolesAsync(owner.UserName)).Order().ShouldBe([RoleNames.Admin, RoleNames.SuperAdmin, RoleNames.User]);
    }

    /// <summary>Starts a second app instance on the same database, so the startup seeder runs with these settings.</summary>
    private async Task StartWithSeedAsync(string email, string password)
    {
        await using var factory = app.CreateFactory(new Dictionary<string, string?>
        {
            ["Seed:SuperAdmin:Email"] = email,
            ["Seed:SuperAdmin:Password"] = password,
        });
        _ = factory.Server;
    }

    private async Task<IList<string>> GetRolesAsync(string userName)
    {
        await using var scope = app.Factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var user = await users.FindByNameAsync(userName);
        user.ShouldNotBeNull();
        return await users.GetRolesAsync(user);
    }
}
