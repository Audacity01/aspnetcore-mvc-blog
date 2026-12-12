using MvcBlog.Web.Models.Domain;

namespace MvcBlog.Web.Repositories;

public interface IBlogPostCommentRepository
{
    Task AddAsync(BlogPostComment comment, CancellationToken cancellationToken = default);

    /// <summary>Comments on a post, oldest first.</summary>
    Task<IReadOnlyList<BlogPostComment>> GetForPostAsync(Guid blogPostId, CancellationToken cancellationToken = default);
}
