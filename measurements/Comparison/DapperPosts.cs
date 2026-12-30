using Dapper;
using Npgsql;

namespace Comparison;

/// <summary>Posts through Dapper and handwritten SQL, with a row version that prevents lost changes.</summary>
public sealed class DapperPosts(NpgsqlDataSource database) : IPosts
{
    private const string POST_BY_ID =
        "select post_id PostId, author_id AuthorId, content Content, like_count LikeCount, created_at CreatedAt, "
        + "xmin::text::bigint Version from dapper_posts where post_id = @postId";

    public async Task<Post> Post(Guid postId)
    {
        var row = await Row(postId);
        return new Post(row.PostId, row.AuthorId, row.Content, row.LikeCount, row.CreatedAt);
    }

    public async Task<bool> Save(Post post)
    {
        await using var connection = await database.OpenConnectionAsync();
        return await connection.ExecuteAsync(
            "insert into dapper_posts values (@PostId, @AuthorId, @Content, @LikeCount, @CreatedAt)",
            post
        ) == 1;
    }

    public async Task<bool> Like(Guid postId)
    {
        var row = await Row(postId);
        await using var connection = await database.OpenConnectionAsync();
        return await connection.ExecuteAsync(
            "update dapper_posts set like_count = @likes where post_id = @postId and xmin::text::bigint = @version",
            new { likes = row.LikeCount + 1, postId, version = row.Version }
        ) == 1;
    }

    public async Task<int> Count()
    {
        await using var connection = await database.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<int>("select count(*)::int from dapper_posts");
    }

    public async Task<int> CountOf(Guid authorId)
    {
        await using var connection = await database.OpenConnectionAsync();
        return await connection.ExecuteScalarAsync<int>(
            "select count(*)::int from dapper_posts where author_id = @authorId",
            new { authorId }
        );
    }

    private async Task<PostRow> Row(Guid postId)
    {
        await using var connection = await database.OpenConnectionAsync();
        return await connection.QuerySingleAsync<PostRow>(POST_BY_ID, new { postId });
    }

    private sealed class PostRow
    {
        public Guid PostId { get; set; }
        public Guid AuthorId { get; set; }
        public string Content { get; set; } = "";
        public int LikeCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public long Version { get; set; }
    }
}
