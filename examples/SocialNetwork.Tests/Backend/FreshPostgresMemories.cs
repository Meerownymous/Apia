using SocialNetwork.Discussion.Backend;
using SocialNetwork.Membership.Backend;
using SocialNetwork.SocialGraph.Backend;

namespace SocialNetwork.Tests.Backend;

/// <summary>The social network in Postgres at the given connection, each memory in a schema of its own.</summary>
public sealed class FreshPostgresMemories(string connection)
    : FreshMemoriesEnvelope(
        () =>
            new PostgresMembershipMemory(
                Narrowed(connection),
                FreshSchema()
            ),
        () =>
            new PostgresSocialGraphMemory(
                Narrowed(connection),
                FreshSchema()
            ),
        () =>
            new PostgresDiscussionMemory(
                Narrowed(connection),
                FreshSchema()
            )
    )
{
    /// <summary>The connection string with a pool of twelve, whose idle connections close after a second.</summary>
    private static string Narrowed(string connection) =>
        $"{connection};Maximum Pool Size=12;Connection Idle Lifetime=1;Connection Pruning Interval=1";

    /// <summary>The name of a new schema.</summary>
    private static string FreshSchema() => $"social_network_{Guid.NewGuid():N}";
}
