using Microsoft.EntityFrameworkCore;
using MvcBlog.Web.Data;
using MvcBlog.Web.Models.Domain;

namespace MvcBlog.Web.Repositories;

public class BlogPostRepository(BlogDbContext db) : IBlogPostRepository
{
    public async Task<IReadOnlyList<BlogPost>> GetAllAsync(bool includeHidden, CancellationToken cancellationToken = default)
    {
        var query = db.BlogPosts.AsNoTracking().Include(p => p.Tags).AsQueryable();
        if (!includeHidden)
        {
            query = query.Where(p => p.Visible);
        }

        return await query
            .OrderByDescending(p => p.PublishedDate)
            .ThenBy(p => p.Heading)
            .ToListAsync(cancellationToken);
    }

    public Task<BlogPost?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.BlogPosts.AsNoTracking().Include(p => p.Tags).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<BlogPost?> GetByUrlHandleAsync(string urlHandle, CancellationToken cancellationToken = default) =>
        db.BlogPosts.AsNoTracking().Include(p => p.Tags).FirstOrDefaultAsync(p => p.UrlHandle == urlHandle, cancellationToken);

    public Task<bool> IsVisibleAsync(Guid id, CancellationToken cancellationToken = default) =>
        db.BlogPosts.AnyAsync(p => p.Id == id && p.Visible, cancellationToken);

    public Task<bool> UrlHandleExistsAsync(string urlHandle, Guid? exceptPostId = null, CancellationToken cancellationToken = default) =>
        db.BlogPosts.AnyAsync(p => p.UrlHandle == urlHandle && p.Id != exceptPostId, cancellationToken);

    public async Task AddAsync(BlogPost post, CancellationToken cancellationToken = default)
    {
        db.BlogPosts.Add(post);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> UpdateAsync(BlogPost post, CancellationToken cancellationToken = default)
    {
        var existing = await db.BlogPosts.Include(p => p.Tags).FirstOrDefaultAsync(p => p.Id == post.Id, cancellationToken);
        if (existing is null)
        {
            return false;
        }

        existing.Heading = post.Heading;
        existing.PageTitle = post.PageTitle;
        existing.Content = post.Content;
        existing.ShortDescription = post.ShortDescription;
        existing.FeaturedImageUrl = post.FeaturedImageUrl;
        existing.UrlHandle = post.UrlHandle;
        existing.PublishedDate = post.PublishedDate;
        existing.Author = post.Author;
        existing.Visible = post.Visible;
        existing.Tags = post.Tags;

        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default) =>
        await db.BlogPosts.Where(p => p.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
}
