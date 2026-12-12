using Apia.Memory.Scope;
using Npgsql;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.SocialGraph.UseCases.Follows.CountByMember;

namespace SocialNetwork.Backend;

/// <summary>
/// A warp of <see cref="FollowerCountByMemberQuery"/> counting the followers of the member by a statement on the given
/// schema of the database at the connection string.
/// </summary>
public sealed class PostgresFollowerCountByMemberWarp(string connection, string schema)
    : FollowerCountByMemberQuery.WarpEnvelope(
        (memberId, _) => FollowerCount(connection, schema, memberId),
        scopes => scopes.Covers<Follow>()
    )
{
    /// <summary>The number of followers of the member, none where no follow was ever stored.</summary>
    private static async Task<int> FollowerCount(string connection, string schema, Guid memberId)
    {
        var count = 0;
        try
        {
            await using var database = new NpgsqlConnection(connection);
            await database.OpenAsync();
            await using var statement = new NpgsqlCommand(
                $"select count(*)::int from {schema}.mt_doc_follow where (data ->> 'FollowedId')::uuid = @member",
                database
            );
            statement.Parameters.AddWithValue("member", memberId);
            count = await statement.ExecuteScalarAsync() is int counted ? counted : 0;
        }
        // A table holds the entities of its kind from the first one stored; before that, there are none.
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UndefinedTable)
        {
        }
        return count;
    }
}
