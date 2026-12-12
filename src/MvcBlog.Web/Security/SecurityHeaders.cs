namespace MvcBlog.Web.Security;

/// <summary>Response headers that limit what a browser lets the page do.</summary>
public static class SecurityHeaders
{
    // Quill and Bootstrap Icons come from jsDelivr (pinned, with SRI). Inline styles are needed by Quill.
    // Images may come from any https origin because posts can embed external images.
    public static string ContentSecurityPolicy(bool development) =>
        "default-src 'self'; " +
        "script-src 'self' https://cdn.jsdelivr.net; " +
        "style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net; " +
        "font-src 'self' https://cdn.jsdelivr.net; " +
        "img-src 'self' data: https:; " +
        // In Development, hot reload talks to the IDE over a WebSocket.
        (development ? "connect-src 'self' ws: wss:; " : "connect-src 'self'; ") +
        "object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'";

    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app, IHostEnvironment environment)
    {
        var policy = ContentSecurityPolicy(environment.IsDevelopment());

        return app.Use(async (context, next) =>
        {
            var headers = context.Response.Headers;
            headers.ContentSecurityPolicy = policy;
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
            await next(context);
        });
    }
}
