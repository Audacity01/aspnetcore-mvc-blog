using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MvcBlog.Web.Authorization;
using MvcBlog.Web.Models.Domain;
using MvcBlog.Web.Models.ViewModels;
using MvcBlog.Web.Repositories;
using MvcBlog.Web.Services;

namespace MvcBlog.Web.Controllers;

[Authorize(Policy = Policies.ManageContent)]
public class AdminBlogPostsController(
    IBlogPostRepository posts,
    ITagRepository tags,
    PostContentSanitizer sanitizer) : Controller
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken) =>
        View(await posts.GetAllAsync(includeHidden: true, cancellationToken));

    [HttpGet]
    public async Task<IActionResult> Add(CancellationToken cancellationToken)
    {
        var form = new BlogPostForm { Author = User.Identity?.Name ?? string.Empty };
        return View(await WithTagsAsync(form, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> Add(BlogPostForm form, CancellationToken cancellationToken)
    {
        form.Id = null;
        var post = await ValidateAsync(form, cancellationToken);
        if (post is null)
        {
            return View(await WithTagsAsync(form, cancellationToken));
        }

        await posts.AddAsync(post, cancellationToken);
        this.SetNotice($"Post \"{post.Heading}\" created.");
        return RedirectToAction(nameof(List));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
    {
        var post = await posts.GetAsync(id, cancellationToken);
        if (post is null)
        {
            return NotFound();
        }

        var form = new BlogPostForm
        {
            Id = post.Id,
            Heading = post.Heading,
            PageTitle = post.PageTitle,
            Content = post.Content,
            ShortDescription = post.ShortDescription,
            FeaturedImageUrl = post.FeaturedImageUrl,
            UrlHandle = post.UrlHandle,
            PublishedDate = post.PublishedDate,
            Author = post.Author,
            Visible = post.Visible,
            SelectedTagIds = [.. post.Tags.Select(t => t.Id)],
        };
        return View(await WithTagsAsync(form, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Guid id, BlogPostForm form, CancellationToken cancellationToken)
    {
        form.Id = id;
        var post = await ValidateAsync(form, cancellationToken);
        if (post is null)
        {
            return View(await WithTagsAsync(form, cancellationToken));
        }

        if (!await posts.UpdateAsync(post, cancellationToken))
        {
            return NotFound();
        }

        this.SetNotice($"Post \"{post.Heading}\" saved.");
        return RedirectToAction(nameof(List));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        if (!await posts.DeleteAsync(id, cancellationToken))
        {
            return NotFound();
        }

        this.SetNotice("Post deleted.");
        return RedirectToAction(nameof(List));
    }

    /// <summary>Validates the form and maps it to a post with sanitized content, or returns null with ModelState errors.</summary>
    private async Task<BlogPost?> ValidateAsync(BlogPostForm form, CancellationToken cancellationToken)
    {
        var content = sanitizer.Sanitize(form.Content);
        if (ModelState.IsValid && string.IsNullOrWhiteSpace(content))
        {
            ModelState.AddModelError(nameof(BlogPostForm.Content), "The post needs some content.");
        }

        if (ModelState.IsValid && await posts.UrlHandleExistsAsync(form.UrlHandle, form.Id, cancellationToken))
        {
            ModelState.AddModelError(nameof(BlogPostForm.UrlHandle), "Another post already uses this URL handle.");
        }

        if (!ModelState.IsValid)
        {
            return null;
        }

        return new BlogPost
        {
            Id = form.Id ?? Guid.Empty,
            Heading = form.Heading.Trim(),
            PageTitle = form.PageTitle.Trim(),
            Content = content,
            ShortDescription = form.ShortDescription.Trim(),
            FeaturedImageUrl = string.IsNullOrWhiteSpace(form.FeaturedImageUrl) ? null : form.FeaturedImageUrl,
            UrlHandle = form.UrlHandle,
            PublishedDate = DateTime.SpecifyKind(form.PublishedDate.Date, DateTimeKind.Utc),
            Author = form.Author.Trim(),
            Visible = form.Visible,
            Tags = await tags.GetByIdsAsync(form.SelectedTagIds, cancellationToken),
        };
    }

    private async Task<BlogPostForm> WithTagsAsync(BlogPostForm form, CancellationToken cancellationToken)
    {
        var allTags = await tags.GetAllAsync(cancellationToken);
        form.AvailableTags = allTags.Select(t => new SelectListItem(t.DisplayName, t.Id.ToString(), form.SelectedTagIds.Contains(t.Id)));
        return form;
    }
}
