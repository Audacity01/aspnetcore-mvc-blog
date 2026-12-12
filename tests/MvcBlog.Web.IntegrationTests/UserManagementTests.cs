using System.Net;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using MvcBlog.Web.Authorization;
using MvcBlog.Web.IntegrationTests.Infrastructure;

namespace MvcBlog.Web.IntegrationTests;

/// <summary>The SuperAdmin-only users page: creating admins and the accounts that cannot be deleted.</summary>
public class UserManagementTests(BlogAppFixture app)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private async Task<IdentityUser?> FindAsync(string userName)
    {
        await using var scope = app.Factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>().FindByNameAsync(userName);
    }

    [Fact]
    public async Task The_super_admin_can_create_an_admin_who_can_then_write_posts()
    {
        using var superAdmin = await app.SignInAsSuperAdminAsync();
        var name = $"editor{Guid.NewGuid():N}"[..16];
        const string Password = "Editor!Pass1";

        using var response = await superAdmin.PostFormAsync("/AdminUsers/List", "/AdminUsers/Create",
        [
            new("NewUser.Username", name),
            new("NewUser.Email", $"{name}@tests.local"),
            new("NewUser.Password", Password),
            new("NewUser.GrantAdmin", "true"),
        ]);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        using var editor = app.CreateClient();
        await editor.LoginAsync(name, Password);
        using var page = await editor.GetAsync("/AdminBlogPosts/Add", Token);
        page.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Invalid_accounts_are_rejected_with_the_reason()
    {
        using var superAdmin = await app.SignInAsSuperAdminAsync();

        using var response = await superAdmin.PostFormAsync("/AdminUsers/List", "/AdminUsers/Create",
        [
            new("NewUser.Username", "x"),
            new("NewUser.Email", "not-an-email"),
            new("NewUser.Password", "short"),
        ]);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var html = await response.Content.ReadAsStringAsync(Token);
        html.ShouldContain("The Email field is not a valid e-mail address.");
        html.ShouldContain("The field Password must be a string with a minimum length of 8");
    }

    [Fact]
    public async Task The_super_admin_can_delete_a_reader()
    {
        var reader = await app.CreateUserAsync(RoleNames.User);
        using var superAdmin = await app.SignInAsSuperAdminAsync();

        using var response = await superAdmin.PostFormAsync("/AdminUsers/List", $"/AdminUsers/Delete/{(await FindAsync(reader.UserName))!.Id}", []);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        (await FindAsync(reader.UserName)).ShouldBeNull();
    }

    [Fact]
    public async Task Super_admin_accounts_cannot_be_deleted()
    {
        var other = await app.CreateUserAsync(RoleNames.User, RoleNames.Admin, RoleNames.SuperAdmin);
        using var superAdmin = await app.SignInAsSuperAdminAsync();
        var self = await FindAsync(app.SuperAdminEmail);

        using var deleteOther = await superAdmin.PostFormAsync("/AdminUsers/List", $"/AdminUsers/Delete/{(await FindAsync(other.UserName))!.Id}", []);
        using var deleteSelf = await superAdmin.PostFormAsync("/AdminUsers/List", $"/AdminUsers/Delete/{self!.Id}", []);

        (await FindAsync(other.UserName)).ShouldNotBeNull();
        (await FindAsync(app.SuperAdminEmail)).ShouldNotBeNull();
        (await superAdmin.GetStringAsync("/AdminUsers/List", Token)).ShouldContain(other.UserName);
    }
}
