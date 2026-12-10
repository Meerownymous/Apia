using Apia.Memory;
using SocialNetwork.Backend;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.SocialGraph.Backend;

/// <summary>Who follows whom, kept in a Postgres schema.</summary>
public sealed class PostgresSocialGraphMemory(string connection, string schema) : MemoryEnvelope(
    new IndexedPostgresMemory(
        connection,
        schema,
        new SocialGraphBlueprint(),
        options =>
            options.Schema.For<Follow>()
                .Identity(follow => follow.FollowId)
                .Index(follow => follow.FollowerId)
                .Index(follow => follow.FollowedId)
    )
);
