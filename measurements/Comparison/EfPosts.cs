using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Npgsql;

namespace Comparison;

/// <summary>
/// Posts through EF Core with pooled contexts, reads without tracking, and a row version that prevents lost changes.
/// </summary>
public sealed class EfPosts(NpgsqlDataSource database) : IPosts
{
    private readonly PooledDbContextFactory<PostContext> contexts =
        new(new DbContextOptionsBuilder<PostContext>().UseNpgsql(database).Options);

    public async Task<Post> Post(Guid postId)
    {
        await using var context = contexts.CreateDbContext();
        var row = await context.Posts.AsNoTracking().SingleAsync(post => post.PostId == postId);
        return new Post(row.PostId, row.AuthorId, row.Content, row.LikeCount, row.CreatedAt);
    }

    public async Task<bool> Save(Post post)
    {
        await using var context = contexts.CreateDbContext();
        context.Posts.Add(
            new PostRow
            {
                PostId = post.PostId,
                AuthorId = post.AuthorId,
                Content = post.Content,
                LikeCount = post.LikeCount,
                CreatedAt = post.CreatedAt
            }
        );
        return await context.SaveChangesAsync() == 1;
    }

    public async Task<bool> Like(Guid postId)
    {
        await using var context = contexts.CreateDbContext();
        var row = await context.Posts.SingleAsync(post => post.PostId == postId);
        row.LikeCount++;
        try
        {
            return await context.SaveChangesAsync() == 1;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public async Task<int> Count()
    {
        await using var context = contexts.CreateDbContext();
        return await context.Posts.CountAsync();
    }

    public async Task<int> CountOf(Guid authorId)
    {
        await using var context = contexts.CreateDbContext();
        return await context.Posts.CountAsync(post => post.AuthorId == authorId);
    }

    private sealed class PostRow
    {
        public Guid PostId { get; set; }
        public Guid AuthorId { get; set; }
        public string Content { get; set; } = "";
        public int LikeCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public uint Version { get; set; }
    }

    private sealed class PostContext(DbContextOptions<PostContext> options) : DbContext(options)
    {
        public DbSet<PostRow> Posts => Set<PostRow>();

        protected override void OnModelCreating(ModelBuilder model) =>
            model.Entity<PostRow>(row =>
            {
                row.ToTable("ef_posts");
                row.HasKey(post => post.PostId);
                row.Property(post => post.PostId).HasColumnName("post_id").ValueGeneratedNever();
                row.Property(post => post.AuthorId).HasColumnName("author_id");
                row.Property(post => post.Content).HasColumnName("content");
                row.Property(post => post.LikeCount).HasColumnName("like_count");
                row.Property(post => post.CreatedAt).HasColumnName("created_at");
                row.Property(post => post.Version).IsRowVersion();
            });
    }
}
