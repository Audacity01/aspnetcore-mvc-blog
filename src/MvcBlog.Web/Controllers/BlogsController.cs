using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MvcBlog.Web.Authorization;
using MvcBlog.Web.Models.Domain;
using MvcBlog.Web.Models.ViewModels;
using MvcBlog.Web.Repositories;

namespace MvcBlog.Web.Controllers;

[Route("blogs")]
public class BlogsController(
    IBlogPostRepository posts,
    IBlogPostLikeRepository likes,
    IBlogPostCommentRepository comments,
    IUserRepository users) : Controller
{
    [HttpGet("{urlHandle}")]
    public async Task<IActionResult> Index(string urlHandle, CancellationToken cancellationToken)
    {
        var post = await FindReadablePostAsync(urlHandle, cancellationToken);
        return post is null ? NotFound() : View(await BuildModelAsync(post, new CommentForm(), cancellationToken));
    }

    [HttpPost("{urlHandle}/comments")]
    [Authorize]
    public async Task<IActionResult> AddComment(
        string urlHandle,
        [Bind(Prefix = nameof(BlogDetailsViewModel.NewComment))] CommentForm form,
        CancellationToken cancellationToken)
    {
        var post = await FindReadablePostAsync(urlHandle, cancellationToken);
        if (post is null)
        {
            return NotFound();
        }

        if (!ModelState.IsValid)
        {
            return View(nameof(Index), await BuildModelAsync(post, form, cancellationToken));
        }

        await comments.AddAsync(new BlogPostComment
        {
            BlogPostId = post.Id,
            UserId = User.GetUserGuid() ?? throw new InvalidOperationException("Signed-in user without an id claim."),
            Description = form.Description.Trim(),
            DateAdded = DateTime.UtcNow,
        }, cancellationToken);

        this.SetNotice("Comment posted.");
        return RedirectToAction(nameof(Index), new { urlHandle });
    }

    /// <summary>Hidden posts exist only for admins; everyone else gets a 404.</summary>
    private async Task<BlogPost?> FindReadablePostAsync(string urlHandle, CancellationToken cancellationToken)
    {
        var post = await posts.GetByUrlHandleAsync(urlHandle, cancellationToken);
        return post is not null && (post.Visible || User.IsInRole(RoleNames.Admin) || User.IsInRole(RoleNames.SuperAdmin))
            ? post
            : null;
    }

    private async Task<BlogDetailsViewModel> BuildModelAsync(BlogPost post, CommentForm form, CancellationToken cancellationToken)
    {
        var postComments = await comments.GetForPostAsync(post.Id, cancellationToken);
        var authorNames = await users.GetUserNamesAsync(postComments.Select(c => c.UserId), cancellationToken);
        var userId = User.GetUserGuid();

        return new BlogDetailsViewModel
        {
            Post = post,
            TotalLikes = await likes.CountAsync(post.Id, cancellationToken),
            Liked = userId is { } id && await likes.HasLikedAsync(post.Id, id, cancellationToken),
            Comments = [.. postComments.Select(c => new CommentViewModel(
                c.Description,
                c.DateAdded,
                authorNames.TryGetValue(c.UserId, out var name) ? name : "[deleted user]"))],
            NewComment = form,
        };
    }
}
