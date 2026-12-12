using Microsoft.EntityFrameworkCore;
using MvcBlog.Web.Data;
using MvcBlog.Web.Models.Domain;

namespace MvcBlog.Web.Repositories;

public class BlogPostCommentRepository(BlogDbContext db) : IBlogPostCommentRepository
{
    public async Task AddAsync(BlogPostComment comment, CancellationToken cancellationToken = default)
    {
        db.BlogPostComments.Add(comment);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<BlogPostComment>> GetForPostAsync(Guid blogPostId, CancellationToken cancellationToken = default) =>
        await db.BlogPostComments.AsNoTracking()
            .Where(c => c.BlogPostId == blogPostId)
            .OrderBy(c => c.DateAdded)
            .ToListAsync(cancellationToken);
}
