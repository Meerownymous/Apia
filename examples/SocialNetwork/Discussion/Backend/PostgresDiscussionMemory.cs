using Apia.Memory;
using Apia.Postgres;

namespace SocialNetwork.Discussion.Backend;

/// <summary>The posts with their comments and likes, kept in a Postgres schema.</summary>
public sealed class PostgresDiscussionMemory(string connection, string schema) : MemoryEnvelope(
    new PostgresMemory(
        connection,
        schema,
        new DiscussionBlueprint()
    )
);
