using System.Linq.Expressions;
using System.Text.Json;
using Apia.Memory.Scope;
using Apia.Query;
using Npgsql;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.SocialGraph.UseCases.Follows.CountByMember;

namespace SocialNetwork.Backend;

/// <summary>A warp of <see cref="FollowerCountQuery"/> that counts the followers in Postgres.</summary>
public sealed class PostgresFollowerCountWarp(string connection, string schema)
    : ProjectionWarpEnvelope<FollowerCountQuery.Terms, int>(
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
    /// <summary>The number of followers of the member, counted within the scope of follows.</summary>
    private static async Task<int> FollowerCount(
        string connection,
        string schema,
        Guid memberId,
        Expression<Func<Follow, bool>> followInScope
    ) =>
        // A scope that includes every follow leaves the count to the database.
        // System.Linq.Expressions tells its nodes apart by their class alone.
#pragma warning disable STRICT1022
        followInScope.Body is ConstantExpression { Value: true }
            ? await CountOfStoredFollows(connection, schema, memberId)
            : (await FollowsToMember(connection, schema, memberId))
                .Count(followInScope.Compile());
#pragma warning restore STRICT1022

    /// <summary>The number of stored follows of the member.</summary>
    private static async Task<int> CountOfStoredFollows(string connection, string schema, Guid memberId)
    {
        var count = 0;
        try
        {
            await using var database = new NpgsqlConnection(connection);
            await database.OpenAsync();
            await using var command = new NpgsqlCommand(
                $"select count(*)::int from {schema}.mt_doc_follow where (data ->> 'FollowedId')::uuid = @member",
                database
            );
            command.Parameters.AddWithValue("member", memberId);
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

    /// <summary>The stored follows of the member.</summary>
    private static async Task<IReadOnlyList<Follow>> FollowsToMember(string connection, string schema, Guid memberId)
    {
        var follows = new List<Follow>();
        try
        {
            await using var database = new NpgsqlConnection(connection);
            await database.OpenAsync();
            await using var command = new NpgsqlCommand(
                $"select data from {schema}.mt_doc_follow where (data ->> 'FollowedId')::uuid = @member",
                database
            );
            command.Parameters.AddWithValue("member", memberId);
            await using var rows = await command.ExecuteReaderAsync();
            while (await rows.ReadAsync())
                follows.Add(
                    StoredFollow(
                        JsonSerializer.Deserialize<Follow>(
                            rows.GetString(0)
                        )
                    )
                );
        }
        // A table holds the entities of its kind from the first one stored; before that, there are none.
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UndefinedTable)
        {
        }
        return follows;
    }

    /// <summary>The follow that a row holds as JSON, refusing a row that holds none.</summary>
    private static Follow StoredFollow(Follow? follow) =>
        // System.Text.Json answers null for the JSON literal null.
#pragma warning disable STRICT1016
        follow == null
            ? throw new InvalidOperationException("A follow was stored as JSON null.")
            : follow;
#pragma warning restore STRICT1016
}
