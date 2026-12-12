namespace MvcBlog.Web.Models.Domain;

/// <summary>One like per user per post, enforced by a unique index on (BlogPostId, UserId).</summary>
public class BlogPostLike
{
    public Guid Id { get; set; }

    public Guid BlogPostId { get; set; }

    public Guid UserId { get; set; }
}
