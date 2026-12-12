using MvcBlog.Web.Models.Domain;

namespace MvcBlog.Web.Repositories;

public interface ITagRepository
{
    Task<IReadOnlyList<Tag>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<Tag?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Tracked tags for assigning to a post, loaded in one query. Unknown ids are ignored.</summary>
    Task<List<Tag>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default);

    /// <summary>True when another tag (not <paramref name="exceptTagId"/>) already has this name.</summary>
    Task<bool> NameExistsAsync(string name, Guid? exceptTagId = null, CancellationToken cancellationToken = default);

    Task AddAsync(Tag tag, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(Tag tag, CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
