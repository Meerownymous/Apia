using SocialNetwork.Discussion.Backend;
using SocialNetwork.Membership.Backend;
using SocialNetwork.SocialGraph.Backend;

namespace SocialNetwork.Tests.Backend;

/// <summary>The social network in Postgres at the given connection, each memory in a schema of its own.</summary>
public sealed class FreshPostgresMemories(string connection)
    : FreshMemoriesEnvelope(
        () =>
            new PostgresMembershipMemory(
                IdleLimited(connection),
                FreshSchema()
            ),
        () =>
            new PostgresSocialGraphMemory(
                IdleLimited(connection),
                FreshSchema()
            ),
        () =>
            new PostgresDiscussionMemory(
                IdleLimited(connection),
                FreshSchema()
            )
    )
{
    /// <summary>The connection string, whose idle connections close after a second.</summary>
    private static string IdleLimited(string connection) =>
        $"{connection};Connection Idle Lifetime=1;Connection Pruning Interval=1";

    /// <summary>The name of a new schema.</summary>
    private static string FreshSchema() => $"social_network_{Guid.NewGuid():N}";
}
