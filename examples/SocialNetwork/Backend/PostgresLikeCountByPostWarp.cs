using Apia.Memory.Scope;
using Npgsql;
using SocialNetwork.Discussion.UseCases.Likes;
using SocialNetwork.Discussion.UseCases.Likes.CountByPost;

namespace SocialNetwork.Backend;

/// <summary>
/// A warp of <see cref="LikeCountByPostQuery"/> counting the likes of the post by a statement on the given schema of the
/// database at the connection string.
/// </summary>
public sealed class PostgresLikeCountByPostWarp(string connection, string schema) : LikeCountByPostQuery.WarpEnvelope(
    (postId, _) => LikeCount(connection, schema, postId),
    scopes => scopes.Covers<Like>()
)
{
    /// <summary>The number of likes of the post, none where no like was ever stored.</summary>
    private static async Task<int> LikeCount(string connection, string schema, Guid postId)
    {
        var count = 0;
        try
        {
            await using var database = new NpgsqlConnection(connection);
            await database.OpenAsync();
            await using var statement = new NpgsqlCommand(
                $"select count(*)::int from {schema}.mt_doc_like where (data ->> 'PostId')::uuid = @post",
                database
            );
            statement.Parameters.AddWithValue("post", postId);
            count = await statement.ExecuteScalarAsync() is int counted ? counted : 0;
        }
        // A table holds the entities of its kind from the first one stored; before that, there are none.
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UndefinedTable)
        {
        }
        return count;
    }
}
