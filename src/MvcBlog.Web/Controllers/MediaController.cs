using Microsoft.AspNetCore.Mvc;
using MvcBlog.Web.Storage;

namespace MvcBlog.Web.Controllers;

/// <summary>
/// Serves stored images through the app, so the blob container (or upload folder) never needs public access.
/// </summary>
public sealed class MediaController(IImageStorage storage) : Controller
{
    [HttpGet("/media/{name}")]
    public async Task<IActionResult> Get(string name, CancellationToken cancellationToken)
    {
        var format = ImageNames.IsValid(name) ? ImageFormat.FromFileName(name) : null;
        if (format is null)
        {
            return NotFound();
        }

        var content = await storage.OpenReadAsync(name, cancellationToken);
        if (content is null)
        {
            return NotFound();
        }

        // Names are unique and content never changes, so browsers and CDNs may cache for a year.
        Response.Headers.CacheControl = "public, max-age=31536000, immutable";
        return File(content, format.ContentType);
    }
}
