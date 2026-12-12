namespace MvcBlog.Web.Models.Domain;

public class BlogPostComment
{
    public Guid Id { get; set; }

    public required string Description { get; set; }

    public Guid BlogPostId { get; set; }

    /// <summary>Identity user id. Identity lives in its own context, so there is no foreign key.</summary>
    public Guid UserId { get; set; }

    /// <summary>When the comment was posted (UTC).</summary>
    public DateTime DateAdded { get; set; }
}
