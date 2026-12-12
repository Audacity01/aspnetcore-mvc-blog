using Microsoft.EntityFrameworkCore;
using MvcBlog.Web.Models.Domain;

namespace MvcBlog.Web.Data;

public class BlogDbContext(DbContextOptions<BlogDbContext> options) : DbContext(options)
{
    public const int UrlHandleMaxLength = 200;

    public DbSet<BlogPost> BlogPosts => Set<BlogPost>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<BlogPostComment> BlogPostComments => Set<BlogPostComment>();

    public DbSet<BlogPostLike> BlogPostLikes => Set<BlogPostLike>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BlogPost>(post =>
        {
            post.Property(p => p.Heading).HasMaxLength(200);
            post.Property(p => p.PageTitle).HasMaxLength(200);
            post.Property(p => p.ShortDescription).HasMaxLength(500);
            post.Property(p => p.FeaturedImageUrl).HasMaxLength(500);
            post.Property(p => p.UrlHandle).HasMaxLength(UrlHandleMaxLength);
            post.Property(p => p.Author).HasMaxLength(100);
            post.HasIndex(p => p.UrlHandle).IsUnique();
            post.HasIndex(p => new { p.Visible, p.PublishedDate });

            post.HasMany(p => p.Tags).WithMany(t => t.BlogPosts).UsingEntity("BlogPostTags");
            post.HasMany(p => p.Comments).WithOne().HasForeignKey(c => c.BlogPostId).OnDelete(DeleteBehavior.Cascade);
            post.HasMany(p => p.Likes).WithOne().HasForeignKey(l => l.BlogPostId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Tag>(tag =>
        {
            tag.Property(t => t.Name).HasMaxLength(50);
            tag.Property(t => t.DisplayName).HasMaxLength(50);
            // The name is the tag's short key. SQL Server's default collation makes this case-insensitive.
            tag.HasIndex(t => t.Name).IsUnique();
        });

        modelBuilder.Entity<BlogPostComment>(comment =>
        {
            comment.Property(c => c.Description).HasMaxLength(1000);
        });

        modelBuilder.Entity<BlogPostLike>(like =>
        {
            like.HasIndex(l => new { l.BlogPostId, l.UserId }).IsUnique();
        });
    }
}
