using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MvcBlog.Web.Models;

namespace MvcBlog.Web.Controllers;

/// <summary>
/// Error pages. Requests under /api get RFC 9457 problem details; pages get a friendly view. Exception details are
/// never shown outside Development.
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
[IgnoreAntiforgeryToken]
[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
public class ErrorController : Controller
{
    [Route("/error")]
    public IActionResult Error()
    {
        var path = HttpContext.Features.Get<IExceptionHandlerPathFeature>()?.Path;
        if (IsApi(path))
        {
            return Problem(title: "An unexpected error occurred.", statusCode: StatusCodes.Status500InternalServerError);
        }

        Response.StatusCode = StatusCodes.Status500InternalServerError;
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    // Only error statuses: the code becomes the response status, so /error/1 must not produce "HTTP/1.1 1".
    [Route("/error/{statusCode:int:range(400,599)}")]
    public IActionResult Status(int statusCode)
    {
        var path = HttpContext.Features.Get<IStatusCodeReExecuteFeature>()?.OriginalPath;
        if (IsApi(path))
        {
            return Problem(statusCode: statusCode);
        }

        Response.StatusCode = statusCode;
        return View("StatusCode", statusCode);
    }

    private static bool IsApi(string? path) => path?.StartsWith("/api/", StringComparison.OrdinalIgnoreCase) == true;
}
