using System.Net;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;

namespace MvcBlog.Web.IntegrationTests.Infrastructure;

/// <summary>Browser-like helpers: read antiforgery tokens from pages and post forms the way the views do.</summary>
public static partial class HttpClientExtensions
{
    /// <summary>The hidden __RequestVerificationToken field of the first form on a page.</summary>
    public static async Task<string> GetFormTokenAsync(this HttpClient client, string pageUrl)
    {
        var html = await client.GetStringAsync(pageUrl);
        var match = FormToken().Match(html);
        match.Success.ShouldBeTrue($"no antiforgery field on {pageUrl}");
        return match.Groups[1].Value;
    }

    /// <summary>The token the layout renders for fetch() calls (meta name="csrf-token").</summary>
    public static async Task<string> GetHeaderTokenAsync(this HttpClient client)
    {
        var html = await client.GetStringAsync("/");
        var match = MetaToken().Match(html);
        match.Success.ShouldBeTrue("no csrf-token meta tag");
        return match.Groups[1].Value;
    }

    /// <summary>Loads <paramref name="pageUrl"/> for its token, then posts the fields to <paramref name="postUrl"/>.</summary>
    public static async Task<HttpResponseMessage> PostFormAsync(
        this HttpClient client,
        string pageUrl,
        string postUrl,
        IEnumerable<KeyValuePair<string, string>> fields)
    {
        var token = await client.GetFormTokenAsync(pageUrl);
        var form = fields.Append(new("__RequestVerificationToken", token)).ToList();
        using var content = new FormUrlEncodedContent(form);
        return await client.PostAsync(postUrl, content);
    }

    public static Task<HttpResponseMessage> PostFormAsync(this HttpClient client, string url, params (string Key, string Value)[] fields) =>
        client.PostFormAsync(url, url, fields.Select(f => new KeyValuePair<string, string>(f.Key, f.Value)));

    public static async Task LoginAsync(this HttpClient client, string userName, string password)
    {
        using var response = await client.PostFormAsync("/Account/Login", ("Username", userName), ("Password", password));
        response.StatusCode.ShouldBe(HttpStatusCode.Redirect, $"login failed for {userName}");
    }

    /// <summary>Sends an API request with the antiforgery header, as likes.js and post-editor.js do.</summary>
    public static async Task<HttpResponseMessage> SendApiAsync(this HttpClient client, HttpMethod method, string url, HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, url) { Content = content };
        request.Headers.Add("X-CSRF-TOKEN", await client.GetHeaderTokenAsync());
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return await client.SendAsync(request);
    }

    public static async Task<HttpResponseMessage> UploadImageAsync(this HttpClient client, byte[] bytes, string fileName, string contentType = "image/png")
    {
        using var form = new MultipartFormDataContent();
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(file, "file", fileName);
        return await client.SendApiAsync(HttpMethod.Post, "/api/images", form);
    }

    public static string LocationPath(this HttpResponseMessage response)
    {
        var location = response.Headers.Location ?? throw new InvalidOperationException("No Location header.");
        return location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString;
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex FormToken();

    [GeneratedRegex("<meta name=\"csrf-token\" content=\"([^\"]+)\"")]
    private static partial Regex MetaToken();
}
