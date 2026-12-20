using System.Linq.Expressions;
using System.Text.Json;
using Apia.Memory.Scope;
using Apia.Query;
using Npgsql;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Likes.CountByPost;

namespace SocialNetwork.Backend;

/// <summary>
/// A warp of <see cref="LikeCountQuery"/> that counts the likes in Postgres.
/// </summary>
public sealed class PostgresLikeCountWarp(string connection, string schema)
    : ProjectionWarpEnvelope<LikeCountQuery.Terms, int>(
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
    /// <summary>The number of likes of the post, counted within the scope of likes.</summary>
    private static async Task<int> LikeCount(
        string connection,
        string schema,
        Guid postId,
        Expression<Func<Like, bool>> likeInScope
    ) =>
        // A scope that includes every like leaves the count to the database.
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        likeInScope.Body is ConstantExpression { Value: true }
            ? await CountOfStoredLikes(connection, schema, postId)
            : (await LikesOfPost(connection, schema, postId))
                .Count(likeInScope.Compile());
#pragma warning restore STRICT1022

    /// <summary>The number of stored likes of the post.</summary>
    private static async Task<int> CountOfStoredLikes(string connection, string schema, Guid postId)
    {
        var count = 0;
        try
        {
            await using var database = new NpgsqlConnection(connection);
            await database.OpenAsync();
            await using var command = new NpgsqlCommand(
                $"select count(*)::int from {schema}.mt_doc_like where (data ->> 'PostId')::uuid = @post",
                database
            );
            command.Parameters.AddWithValue("post", postId);
            await using var rows = await command.ExecuteReaderAsync();
            await rows.ReadAsync();
            count = rows.GetInt32(0);
        }
        // A table holds the entities of its kind from the first one stored; before that, there are none.
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UndefinedTable)
        {
        }
        return count;
    }

    /// <summary>The stored likes of the post.</summary>
    private static async Task<IReadOnlyList<Like>> LikesOfPost(string connection, string schema, Guid postId)
    {
        var likes = new List<Like>();
        try
        {
            await using var database = new NpgsqlConnection(connection);
            await database.OpenAsync();
            await using var command = new NpgsqlCommand(
                $"select data from {schema}.mt_doc_like where (data ->> 'PostId')::uuid = @post",
                database
            );
            command.Parameters.AddWithValue("post", postId);
            await using var rows = await command.ExecuteReaderAsync();
            while (await rows.ReadAsync())
                likes.Add(
                    StoredLike(
                        JsonSerializer.Deserialize<Like>(
                            rows.GetString(0)
                        )
                    )
                );
        }
        // A table holds the entities of its kind from the first one stored; before that, there are none.
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UndefinedTable)
        {
        }
        return likes;
    }

    /// <summary>The like that a row holds as JSON, refusing a row that holds none.</summary>
    private static Like StoredLike(Like? like) =>
        // System.Text.Json answers null for the JSON literal null.
#pragma warning disable STRICT1016
        like == null
            ? throw new InvalidOperationException("A like was stored as JSON null.")
            : like;
#pragma warning restore STRICT1016
}
