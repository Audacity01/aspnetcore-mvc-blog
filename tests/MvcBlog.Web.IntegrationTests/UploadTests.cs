using System.Net;
using System.Net.Http.Json;
using System.Text;
using MvcBlog.Web.IntegrationTests.Infrastructure;

namespace MvcBlog.Web.IntegrationTests;

public class UploadTests(BlogAppFixture app)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private sealed record UploadResult(string Url);

    [Fact]
    public async Task An_admin_upload_is_stored_and_served_from_media()
    {
        using var admin = await app.SignInAsSuperAdminAsync();

        using var upload = await admin.UploadImageAsync(TestImages.Png, "photo.png");

        upload.StatusCode.ShouldBe(HttpStatusCode.Created);
        var url = (await upload.Content.ReadFromJsonAsync<UploadResult>(Token))!.Url;
        url.ShouldMatch("^/media/[0-9a-f]{32}\\.png$");
        upload.Headers.Location!.OriginalString.ShouldBe(url);

        using var anonymous = app.CreateClient();
        using var image = await anonymous.GetAsync(url, Token);
        image.StatusCode.ShouldBe(HttpStatusCode.OK);
        image.Content.Headers.ContentType!.MediaType.ShouldBe("image/png");
        image.Headers.CacheControl!.ToString().ShouldContain("immutable");
        (await image.Content.ReadAsByteArrayAsync(Token)).ShouldBe(TestImages.Png);
    }

    [Theory]
    [InlineData("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>", "evil.svg", "image/svg+xml")]
    [InlineData("<svg xmlns=\"http://www.w3.org/2000/svg\"><script>alert(1)</script></svg>", "disguised.png", "image/png")]
    [InlineData("<html><script>alert(1)</script></html>", "page.jpg", "image/jpeg")]
    public async Task Files_that_are_not_images_are_rejected(string content, string fileName, string contentType)
    {
        using var admin = await app.SignInAsSuperAdminAsync();

        using var response = await admin.UploadImageAsync(Encoding.UTF8.GetBytes(content), fileName, contentType);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(Token)).ShouldContain("Only JPEG, PNG, GIF and WebP images are accepted.");
    }

    [Fact]
    public async Task Images_over_the_size_limit_are_rejected()
    {
        using var admin = await app.SignInAsSuperAdminAsync();

        using var response = await admin.UploadImageAsync(TestImages.OversizedPng(BlogAppFactory.MaxUploadBytes + 1), "big.png");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(Token)).ShouldContain("Images can be at most 64 KB.");
    }

    [Fact]
    public async Task The_editor_shows_the_configured_limit()
    {
        using var admin = await app.SignInAsSuperAdminAsync();

        (await admin.GetStringAsync("/AdminBlogPosts/Add", Token)).ShouldContain("JPEG, PNG, GIF or WebP, up to 64 KB.");
    }

    [Theory]
    [InlineData("/media/appsettings.json")]
    [InlineData("/media/..%2Fappsettings.json")]
    [InlineData("/media/0123456789abcdef0123456789abcdef.svg")]
    [InlineData("/media/0123456789abcdef0123456789abcdef.png")]
    public async Task Media_only_serves_stored_images(string path)
    {
        using var client = app.CreateClient();

        using var response = await client.GetAsync(path, Token);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
