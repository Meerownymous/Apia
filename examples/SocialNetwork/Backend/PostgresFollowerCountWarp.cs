using Apia.Memory.Scope;
using Apia.Postgres;
using Apia.Query;
using Marten;
using Npgsql;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.SocialGraph.UseCases.Follows.CountByMember;

namespace SocialNetwork.Backend;

/// <summary>A warp of <see cref="FollowerCountQuery"/> that counts the followers in Postgres.</summary>
public sealed class PostgresFollowerCountWarp(IDocumentStore documents)
    : ProjectionWarpEnvelope<FollowerCountQuery.Terms, int>(
        (terms, _, scopes) =>
            new ScopeNarrowing<Follow>(scopes)
                .Condition()
                .Match(
                    followInScope =>
                        FollowerCount(
                            documents,
                            new PostgresRows<Follow>(documents, followInScope),
                            terms.MemberId
                        ),
                    _ =>
                        FollowerCount(
                            documents,
                            new AllPostgresRows<Follow>(documents),
                            terms.MemberId
                        )
                )
    )
{
    /// <summary>The number of followers of the member among the follows.</summary>
    private static async Task<int> FollowerCount(IDocumentStore documents, IRows follows, Guid memberId)
    {
        await using var database = documents.Storage.Database.CreateConnection();
        await using var command = database.CreateCommand();
        command.CommandText =
            $"select count(*)::int from {await follows.Source(command.Parameters)} f where f.member_followed_id = @member";
        command.Parameters.AddWithValue("member", memberId);
        // The source may take a connection of its own, so this one opens after it.
        await database.OpenAsync();
        await using var rows = await command.ExecuteReaderAsync();
        await rows.ReadAsync();
        return rows.GetInt32(0);
    }
}
