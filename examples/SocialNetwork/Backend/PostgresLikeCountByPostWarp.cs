using System.Linq.Expressions;
using System.Text.Json;
using Apia.Memory.Scope;
using Apia.Query;
using Npgsql;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Likes.CountByPost;

namespace SocialNetwork.Backend;

/// <summary>
/// A warp of <see cref="LikeCountByPostQuery"/> that reads the post's like count from a Postgres table, or counts the
/// post's likes where their scope narrows them.
/// </summary>
public sealed class PostgresLikeCountByPostWarp(string connection, string schema)
    : ProjectionWarpEnvelope<LikeCountByPostQuery.Terms, int>(
        (terms, _, scopes) =>
            LikeCount(
                connection,
                schema,
                terms.PostId,
                new IsInScope<Like>(scopes)
                    .Statement()
            )
    )
{
    /// <summary>The table that keeps the like count of each post.</summary>
    private const string LIKE_COUNT_TABLE = "like_count";

    /// <summary>The number of likes of the post that are in scope.</summary>
    private static async Task<int> LikeCount(
        string connection,
        string schema,
        Guid postId,
        Expression<Func<Like, bool>> likeInScope
    ) =>
        // The kept count holds every like, so it answers where the scope includes every like.
        likeInScope.Body is ConstantExpression { Value: true }
            ? await KeptLikeCount(connection, schema, postId)
            : (await LikesOfPost(connection, schema, postId))
                .Count(likeInScope.Compile());

    /// <summary>The like count of the post that the table keeps, none where no like of it was ever stored.</summary>
    private static async Task<int> KeptLikeCount(string connection, string schema, Guid postId)
    {
        var count = 0;
        try
        {
            await using var database = new NpgsqlConnection(connection);
            await database.OpenAsync();
            await using var statement = new NpgsqlCommand(
                $"select likes from {schema}.{LIKE_COUNT_TABLE} where post_id = @post",
                database
            );
            statement.Parameters.AddWithValue("post", postId);
            count = await statement.ExecuteScalarAsync() is int counted ? counted : 0;
        }
        // The table stands from the first like stored; before that, there are none.
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UndefinedTable)
        {
        }
        return count;
    }

    /// <summary>The stored likes of the post, none where no like was ever stored.</summary>
    private static async Task<IReadOnlyList<Like>> LikesOfPost(string connection, string schema, Guid postId)
    {
        var likes = new List<Like>();
        try
        {
            await using var database = new NpgsqlConnection(connection);
            await database.OpenAsync();
            await using var statement = new NpgsqlCommand(
                $"select data from {schema}.mt_doc_like where (data ->> 'PostId')::uuid = @post",
                database
            );
            statement.Parameters.AddWithValue("post", postId);
            await using var rows = await statement.ExecuteReaderAsync();
            while (await rows.ReadAsync())
                likes.Add(
                    JsonSerializer.Deserialize<Like>(
                        rows.GetString(0)
                    ) ?? throw new InvalidOperationException("A like was stored as JSON null.")
                );
        }
        // A table holds the entities of its kind from the first one stored; before that, there are none.
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UndefinedTable)
        {
        }
        return likes;
    }
}
