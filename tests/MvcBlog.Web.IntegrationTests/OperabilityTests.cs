using System.Net;
using MvcBlog.Web.IntegrationTests.Infrastructure;

namespace MvcBlog.Web.IntegrationTests;

/// <summary>Health checks and error responses.</summary>
public class OperabilityTests(BlogAppFixture app)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task Health_endpoints_report_healthy(string path)
    {
        using var client = app.CreateClient();

        using var response = await client.GetAsync(path, Token);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Token)).ShouldBe("Healthy");
    }

    [Fact]
    public async Task Readiness_fails_but_liveness_passes_when_image_storage_is_unavailable()
    {
        // A file where the upload folder should be, so the folder cannot be created.
        var blocker = Path.GetTempFileName();
        try
        {
            await using var factory = app.CreateFactory(new Dictionary<string, string?> { ["Storage:LocalDisk:RootPath"] = blocker });
            using var client = BlogAppFixture.CreateClient(factory);

            using var live = await client.GetAsync("/health/live", Token);
            using var ready = await client.GetAsync("/health/ready", Token);

            live.StatusCode.ShouldBe(HttpStatusCode.OK);
            ready.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
            (await ready.Content.ReadAsStringAsync(Token)).ShouldBe("Unhealthy");
        }
        finally
        {
            File.Delete(blocker);
        }
    }

    [Fact]
    public async Task Unknown_pages_render_the_not_found_page()
    {
        using var client = app.CreateClient();

        using var response = await client.GetAsync("/no/such/page", Token);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("text/html");
        (await response.Content.ReadAsStringAsync(Token)).ShouldContain("Page not found");
    }

    [Theory]
    [InlineData("/error/1")]
    [InlineData("/error/200")]
    [InlineData("/error/99999")]
    public async Task The_error_page_does_not_echo_arbitrary_status_codes(string path)
    {
        using var client = app.CreateClient();

        using var response = await client.GetAsync(path, Token);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Unknown_api_routes_return_problem_details()
    {
        using var client = app.CreateClient();

        using var response = await client.GetAsync("/api/no-such-endpoint", Token);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");
    }
}
