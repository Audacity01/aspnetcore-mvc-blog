using System.Net;
using MvcBlog.Web.Authorization;
using MvcBlog.Web.IntegrationTests.Infrastructure;

namespace MvcBlog.Web.IntegrationTests;

/// <summary>Authentication, authorization, open-redirect and CSRF protections (README, "Security hardening").</summary>
public class SecurityTests(BlogAppFixture app)
{
    [Theory]
    [InlineData("/AdminBlogPosts/List")]
    [InlineData("/AdminBlogPosts/Add")]
    [InlineData("/AdminTags/List")]
    [InlineData("/AdminUsers/List")]
    public async Task Anonymous_users_are_sent_to_the_login_page(string path)
    {
        using var client = app.CreateClient();

        using var response = await client.GetAsync(path, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.LocationPath().ShouldStartWith("/Account/Login?ReturnUrl=");
    }

    [Fact]
    public async Task Anonymous_users_cannot_upload_images()
    {
        using var client = app.CreateClient();

        using var response = await client.UploadImageAsync(TestImages.Png, "pixel.png");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Anonymous_users_cannot_like_posts()
    {
        var post = await app.CreatePostAsync();
        using var client = app.CreateClient();

        using var response = await client.SendApiAsync(HttpMethod.Post, $"/api/posts/{post.Id}/likes");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Readers_cannot_open_admin_pages_or_upload()
    {
        var (client, _) = await app.SignInAsync(RoleNames.User);
        using (client)
        {
            using var page = await client.GetAsync("/AdminBlogPosts/List", TestContext.Current.CancellationToken);
            page.StatusCode.ShouldBe(HttpStatusCode.Redirect);
            page.LocationPath().ShouldStartWith("/Account/AccessDenied");

            using var upload = await client.UploadImageAsync(TestImages.Png, "pixel.png");
            upload.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        }
    }

    [Fact]
    public async Task Admins_cannot_manage_users_but_the_super_admin_can()
    {
        var (admin, _) = await app.SignInAsync(RoleNames.User, RoleNames.Admin);
        using (admin)
        {
            using var denied = await admin.GetAsync("/AdminUsers/List", TestContext.Current.CancellationToken);
            denied.StatusCode.ShouldBe(HttpStatusCode.Redirect);
            denied.LocationPath().ShouldStartWith("/Account/AccessDenied");
        }

        using var superAdmin = await app.SignInAsSuperAdminAsync();
        using var allowed = await superAdmin.GetAsync("/AdminUsers/List", TestContext.Current.CancellationToken);
        allowed.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("https://evil.example/phish")]
    [InlineData("//evil.example/phish")]
    [InlineData("/\\evil.example/phish")]
    public async Task Login_ignores_return_urls_that_leave_the_site(string returnUrl)
    {
        var user = await app.CreateUserAsync(RoleNames.User);
        using var client = app.CreateClient();

        using var response = await client.PostFormAsync(
            "/Account/Login", ("Username", user.UserName), ("Password", user.Password), ("ReturnUrl", returnUrl));

        response.StatusCode.ShouldBe(HttpStatusCode.Redirect);
        response.LocationPath().ShouldBe("/");
    }

    [Fact]
    public async Task Login_follows_a_local_return_url()
    {
        var user = await app.CreateUserAsync(RoleNames.User);
        using var client = app.CreateClient();

        using var response = await client.PostFormAsync(
            "/Account/Login", ("Username", user.UserName), ("Password", user.Password), ("ReturnUrl", "/Home/Privacy"));

        response.LocationPath().ShouldBe("/Home/Privacy");
    }

    [Fact]
    public async Task Form_posts_without_an_antiforgery_token_are_rejected()
    {
        var user = await app.CreateUserAsync(RoleNames.User);
        using var client = app.CreateClient();
        using var form = new FormUrlEncodedContent([new("Username", user.UserName), new("Password", user.Password)]);

        using var response = await client.PostAsync("/Account/Login", form, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Api_calls_without_the_antiforgery_header_are_rejected()
    {
        var post = await app.CreatePostAsync();
        var (client, _) = await app.SignInAsync(RoleNames.User);
        using (client)
        {
            using var response = await client.PostAsync($"/api/posts/{post.Id}/likes", content: null, TestContext.Current.CancellationToken);

            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        }
    }

    [Fact]
    public async Task Delete_and_logout_do_not_accept_get()
    {
        var post = await app.CreatePostAsync();
        using var admin = await app.SignInAsSuperAdminAsync();

        using var delete = await admin.GetAsync($"/AdminBlogPosts/Delete/{post.Id}", TestContext.Current.CancellationToken);
        using var logout = await admin.GetAsync("/Account/Logout", TestContext.Current.CancellationToken);

        // No endpoint answers GET. Checked exactly: a GET that worked would also be a (non-success) 302 redirect.
        delete.StatusCode.ShouldBeOneOf(HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed);
        logout.StatusCode.ShouldBeOneOf(HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed);
        (await app.QueryDbAsync(db => Task.FromResult(db.BlogPosts.Any(p => p.Id == post.Id)))).ShouldBeTrue();
        using var stillSignedIn = await admin.GetAsync("/AdminUsers/List", TestContext.Current.CancellationToken);
        stillSignedIn.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Pages_send_security_headers()
    {
        using var client = app.CreateClient();

        using var response = await client.GetAsync("/", TestContext.Current.CancellationToken);

        var csp = response.Headers.GetValues("Content-Security-Policy").Single();
        csp.ShouldContain("default-src 'self'");
        csp.ShouldContain("script-src 'self' https://cdn.jsdelivr.net;");
        csp.ShouldContain("frame-ancestors 'none'");
        response.Headers.GetValues("X-Content-Type-Options").Single().ShouldBe("nosniff");
        response.Headers.GetValues("X-Frame-Options").Single().ShouldBe("DENY");
    }
}
