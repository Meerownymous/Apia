using Apia.Memory;
using Apia.Postgres;
using Apia.Query;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.SocialGraph.Backend;

/// <summary>Who follows whom, kept in a Postgres schema.</summary>
public sealed class PostgresSocialGraphMemory(string connection, string schema) : MemoryEnvelope(
    new PostgresMemory(
        connection,
        schema,
        new EmptyWarps(),
        [
            new MemberIndexingPolicy<Follow>(follow => follow.FollowerId),
            new MemberIndexingPolicy<Follow>(follow => follow.FollowedId)
        ],
        new SocialGraphBlueprint()
    )
);
