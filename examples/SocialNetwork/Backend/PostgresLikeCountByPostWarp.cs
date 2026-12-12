using Apia.Memory.Scope;
using Npgsql;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Likes.CountByPost;

namespace SocialNetwork.Backend;

/// <summary>
/// A warp of <see cref="LikeCountByPostQuery"/> reading the like count of the post from the table of the given schema of
/// the database at the connection string that keeps the like count of each post.
/// </summary>
public sealed class PostgresLikeCountByPostWarp(string connection, string schema) : LikeCountByPostQuery.WarpEnvelope(
    (postId, _) => LikeCount(connection, schema, postId),
    scopes => scopes.Covers<Like>()
)
{
    /// <summary>The table that keeps the like count of each post.</summary>
    private const string LIKE_COUNT_TABLE = "like_count";

    /// <summary>The like count of the post, none where no like of it was ever stored.</summary>
    private static async Task<int> LikeCount(string connection, string schema, Guid postId)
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
}
