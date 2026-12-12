using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MvcBlog.Web.Repositories;

namespace MvcBlog.Web.Controllers;

/// <summary>The current like state of a post for the caller.</summary>
public sealed record LikeState(int TotalLikes, bool Liked);

/// <summary>
/// Likes on a post. The user is always taken from the authentication cookie, never from the request, and the
/// unique index on (post, user) keeps it to one like per user.
/// </summary>
[ApiController]
[Route("api/posts/{postId:guid}/likes")]
public sealed class LikesController(IBlogPostRepository posts, IBlogPostLikeRepository likes) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<LikeState>> Get(Guid postId, CancellationToken cancellationToken)
    {
        if (!await posts.IsVisibleAsync(postId, cancellationToken))
        {
            return NotFound();
        }

        var userId = User.GetUserGuid();
        var liked = userId is { } id && await likes.HasLikedAsync(postId, id, cancellationToken);
        return new LikeState(await likes.CountAsync(postId, cancellationToken), liked);
    }

    [HttpPost]
    [Authorize]
    public async Task<ActionResult<LikeState>> Like(Guid postId, CancellationToken cancellationToken)
    {
        if (!await posts.IsVisibleAsync(postId, cancellationToken))
        {
            return NotFound();
        }

        await likes.AddAsync(postId, User.GetUserGuid()!.Value, cancellationToken);
        return new LikeState(await likes.CountAsync(postId, cancellationToken), Liked: true);
    }

    [HttpDelete]
    [Authorize]
    public async Task<ActionResult<LikeState>> Unlike(Guid postId, CancellationToken cancellationToken)
    {
        if (!await posts.IsVisibleAsync(postId, cancellationToken))
        {
            return NotFound();
        }

        await likes.RemoveAsync(postId, User.GetUserGuid()!.Value, cancellationToken);
        return new LikeState(await likes.CountAsync(postId, cancellationToken), Liked: false);
    }
}
