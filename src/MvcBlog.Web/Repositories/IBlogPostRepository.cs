using MvcBlog.Web.Models.Domain;

namespace MvcBlog.Web.Repositories;

public interface IBlogPostRepository
{
    /// <summary>Posts with their tags, newest first. Hidden posts are included only when asked for (admin list).</summary>
    Task<IReadOnlyList<BlogPost>> GetAllAsync(bool includeHidden, CancellationToken cancellationToken = default);

    Task<BlogPost?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<BlogPost?> GetByUrlHandleAsync(string urlHandle, CancellationToken cancellationToken = default);

    /// <summary>True when the post exists and readers can see it.</summary>
    Task<bool> IsVisibleAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> UrlHandleExistsAsync(string urlHandle, Guid? exceptPostId = null, CancellationToken cancellationToken = default);

    Task AddAsync(BlogPost post, CancellationToken cancellationToken = default);

    /// <summary>Copies the editable fields and tags onto the stored post. Returns false if it does not exist.</summary>
    Task<bool> UpdateAsync(BlogPost post, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
