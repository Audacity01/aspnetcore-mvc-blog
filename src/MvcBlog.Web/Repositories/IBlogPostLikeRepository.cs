namespace MvcBlog.Web.Repositories;

public interface IBlogPostLikeRepository
{
    Task<int> CountAsync(Guid blogPostId, CancellationToken cancellationToken = default);

    Task<bool> HasLikedAsync(Guid blogPostId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Adds a like. Idempotent: liking twice keeps one like.</summary>
    Task AddAsync(Guid blogPostId, Guid userId, CancellationToken cancellationToken = default);

    /// <summary>Removes the like of this user, if there is one.</summary>
    Task RemoveAsync(Guid blogPostId, Guid userId, CancellationToken cancellationToken = default);
}
