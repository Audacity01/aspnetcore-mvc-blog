using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MvcBlog.Web.Controllers;

internal static class ControllerExtensions
{
    public const string NoticeKey = "Notice";

    /// <summary>Shows a one-off message on the next page (rendered by the layout).</summary>
    public static void SetNotice(this Controller controller, string message) => controller.TempData[NoticeKey] = message;

    /// <summary>Adds Identity errors to ModelState so the form shows them next to the fields.</summary>
    public static void AddErrors(this Microsoft.AspNetCore.Mvc.ModelBinding.ModelStateDictionary modelState, IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            modelState.AddModelError(string.Empty, error.Description);
        }
    }

    /// <summary>The signed-in user id from the claims (never from the request body).</summary>
    public static Guid? GetUserGuid(this ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
