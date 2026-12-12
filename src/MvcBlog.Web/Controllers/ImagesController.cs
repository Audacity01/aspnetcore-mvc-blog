using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MvcBlog.Web.Authorization;
using MvcBlog.Web.Configuration;
using MvcBlog.Web.Storage;

namespace MvcBlog.Web.Controllers;

/// <summary>Image uploads from the post editor. Admins only; the type is checked from the file content.</summary>
[ApiController]
[Route("api/images")]
[Authorize(Policy = Policies.ManageContent)]
public sealed class ImagesController(IImageStorage storage, IOptions<StorageOptions> options) : ControllerBase
{
    [HttpPost]
    [RequestSizeLimit(StorageOptions.UploadCeilingBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = StorageOptions.UploadCeilingBytes)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Upload(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
        {
            ModelState.AddModelError("file", "Choose an image to upload.");
            return ValidationProblem(ModelState);
        }

        await using var content = file.OpenReadStream();
        var check = await ImageUploadValidator.CheckAsync(content, file.Length, options.Value.MaxUploadBytes, cancellationToken);
        if (!check.IsValid)
        {
            ModelState.AddModelError("file", check.Error!);
            return ValidationProblem(ModelState);
        }

        var name = ImageNames.New(check.Format!);
        await storage.SaveAsync(name, content, check.Format!, cancellationToken);

        var url = ImageNames.ToUrl(name);
        return Created(url, new { url });
    }
}
