using Apia.Memory;
using Apia.Postgres;

namespace SocialNetwork.SocialGraph.Backend;

/// <summary>Who follows whom, kept in a Postgres schema.</summary>
public sealed class PostgresSocialGraphMemory(string connection, string schema) : MemoryEnvelope(
    new PostgresMemory(
        connection,
        schema,
        new SocialGraphBlueprint()
    )
);
