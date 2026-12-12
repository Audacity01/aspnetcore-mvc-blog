namespace MvcBlog.Web.Models.Domain;

public class BlogPost
{
    public Guid Id { get; set; }

    public required string Heading { get; set; }

    public required string PageTitle { get; set; }

    /// <summary>Post body as HTML. Always sanitized before it is saved.</summary>
    public required string Content { get; set; }

    public required string ShortDescription { get; set; }

    /// <summary>Either a <c>/media/...</c> URL served by the app or an absolute https URL.</summary>
    public string? FeaturedImageUrl { get; set; }

    /// <summary>URL slug; unique.</summary>
    public required string UrlHandle { get; set; }

    /// <summary>Publication date (UTC, date part only).</summary>
    public DateTime PublishedDate { get; set; }

    public required string Author { get; set; }

    /// <summary>Hidden posts are only shown to admins.</summary>
    public bool Visible { get; set; }

    public ICollection<Tag> Tags { get; set; } = [];

    public ICollection<BlogPostComment> Comments { get; set; } = [];

    public ICollection<BlogPostLike> Likes { get; set; } = [];
}
