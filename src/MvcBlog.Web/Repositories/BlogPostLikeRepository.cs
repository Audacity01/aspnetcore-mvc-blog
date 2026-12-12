using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MvcBlog.Web.Data;
using MvcBlog.Web.Models.Domain;

namespace MvcBlog.Web.Repositories;

public class BlogPostLikeRepository(BlogDbContext db) : IBlogPostLikeRepository
{
    // SQL Server error numbers for a unique index or unique constraint violation.
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;

    public Task<int> CountAsync(Guid blogPostId, CancellationToken cancellationToken = default) =>
        db.BlogPostLikes.CountAsync(l => l.BlogPostId == blogPostId, cancellationToken);

    public Task<bool> HasLikedAsync(Guid blogPostId, Guid userId, CancellationToken cancellationToken = default) =>
        db.BlogPostLikes.AnyAsync(l => l.BlogPostId == blogPostId && l.UserId == userId, cancellationToken);

    public async Task AddAsync(Guid blogPostId, Guid userId, CancellationToken cancellationToken = default)
    {
        if (await HasLikedAsync(blogPostId, userId, cancellationToken))
        {
            return;
        }

        var like = new BlogPostLike { BlogPostId = blogPostId, UserId = userId };
        db.BlogPostLikes.Add(like);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: UniqueIndexViolation or UniqueConstraintViolation })
        {
            // A concurrent request liked first; the unique index kept it to one like.
            db.Entry(like).State = EntityState.Detached;
        }
    }

    public Task RemoveAsync(Guid blogPostId, Guid userId, CancellationToken cancellationToken = default) =>
        db.BlogPostLikes.Where(l => l.BlogPostId == blogPostId && l.UserId == userId).ExecuteDeleteAsync(cancellationToken);
}
