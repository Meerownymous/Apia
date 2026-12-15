using System.Linq.Expressions;
using System.Text.Json;
using Apia.Memory.Scope;
using Apia.Query;
using Npgsql;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.SocialGraph.UseCases.Follows.CountByMember;

namespace SocialNetwork.Backend;

/// <summary>
/// A warp of <see cref="FollowerCountByMemberQuery"/> counting the followers of the member by statements on a Postgres
/// schema.
/// </summary>
public sealed class PostgresFollowerCountByMemberWarp(string connection, string schema)
    : ProjectionWarpEnvelope<FollowerCountByMemberQuery.Terms, int>(
        (terms, _, scopes) =>
            FollowerCount(
                connection,
                schema,
                terms.MemberId,
                new IsInScope<Follow>(scopes)
                    .Statement()
            )
    )
{
    /// <summary>The number of followers of the member whose follows are in scope.</summary>
    private static async Task<int> FollowerCount(
        string connection,
        string schema,
        Guid memberId,
        Expression<Func<Follow, bool>> followInScope
    ) =>
        // A scope that includes every follow leaves the count to the database.
        followInScope.Body is ConstantExpression { Value: true }
            ? await StoredFollowerCount(connection, schema, memberId)
            : (await FollowsOfMember(connection, schema, memberId))
                .Count(followInScope.Compile());

    /// <summary>The number of stored follows of the member, none where no follow was ever stored.</summary>
    private static async Task<int> StoredFollowerCount(string connection, string schema, Guid memberId)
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

    /// <summary>The stored follows of the member, none where no follow was ever stored.</summary>
    private static async Task<IReadOnlyList<Follow>> FollowsOfMember(string connection, string schema, Guid memberId)
    {
        var follows = new List<Follow>();
        try
        {
            await using var database = new NpgsqlConnection(connection);
            await database.OpenAsync();
            await using var statement = new NpgsqlCommand(
                $"select data from {schema}.mt_doc_follow where (data ->> 'FollowedId')::uuid = @member",
                database
            );
            statement.Parameters.AddWithValue("member", memberId);
            await using var rows = await statement.ExecuteReaderAsync();
            while (await rows.ReadAsync())
                follows.Add(
                    JsonSerializer.Deserialize<Follow>(
                        rows.GetString(0)
                    ) ?? throw new InvalidOperationException("A follow was stored as JSON null.")
                );
        }
        // A table holds the entities of its kind from the first one stored; before that, there are none.
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UndefinedTable)
        {
        }
        return follows;
    }
}
