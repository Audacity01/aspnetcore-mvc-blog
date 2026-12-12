using Microsoft.EntityFrameworkCore;
using MvcBlog.Web.Data;
using MvcBlog.Web.Models.Domain;

namespace MvcBlog.Web.Repositories;

public class TagRepository(BlogDbContext db) : ITagRepository
{
    public async Task<IReadOnlyList<Tag>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await db.Tags.AsNoTracking().OrderBy(t => t.Name).ToListAsync(cancellationToken);

    public Task<Tag?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.Tags.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public Task<List<Tag>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken = default) =>
        ids.Count == 0
            ? Task.FromResult(new List<Tag>())
            : db.Tags.Where(t => ids.Contains(t.Id)).ToListAsync(cancellationToken);

    public Task<bool> NameExistsAsync(string name, Guid? exceptTagId = null, CancellationToken cancellationToken = default) =>
        db.Tags.AnyAsync(t => t.Name == name && t.Id != exceptTagId, cancellationToken);

    public async Task AddAsync(Tag tag, CancellationToken cancellationToken = default)
    {
        db.Tags.Add(tag);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(Tag tag, CancellationToken cancellationToken = default) =>
        await db.Tags.Where(t => t.Id == tag.Id).ExecuteUpdateAsync(
            setters => setters
                .SetProperty(t => t.Name, tag.Name)
                .SetProperty(t => t.DisplayName, tag.DisplayName),
            cancellationToken) > 0;

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // Load the tag so that EF Core also removes its rows from the BlogPostTags join table.
        var tag = await db.Tags.FindAsync([id], cancellationToken);
        if (tag is null)
        {
            return false;
        }

        db.Tags.Remove(tag);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }
}
