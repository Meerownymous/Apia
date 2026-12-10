using SocialNetwork.Content.Backend;
using SocialNetwork.Membership.Backend;
using SocialNetwork.SocialGraph.Backend;

namespace SocialNetwork.Tests.Backend;

/// <summary>The social network in Postgres at the given connection, each memory in a schema of its own.</summary>
public sealed class FreshPostgresMemories(string connection)
    : FreshMemoriesEnvelope(
        () =>
            new PostgresMembershipMemory(
                Pruned(connection),
                FreshSchema()
            ),
        () =>
            new PostgresSocialGraphMemory(
                Pruned(connection),
                FreshSchema()
            ),
        () =>
            new PostgresContentMemory(
                Pruned(connection),
                FreshSchema()
            )
    )
{
    /// <summary>The connection, whose idle connections close after a second.</summary>
    private static string Pruned(string connection) =>
        $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1";

    /// <summary>The name of a schema that nobody has used.</summary>
    private static string FreshSchema() => $"social_network_{Guid.NewGuid():N}";
}
