using Apia.Memory;
using Apia.Postgres;

namespace SocialNetwork.Backend;

/// <summary>The social network kept in a Postgres schema.</summary>
public sealed class PostgresSocialNetworkMemory(string connection, string schema) : MemoryEnvelope(
    new PostgresMemory(
        connection,
        schema,
        new SocialNetworkBlueprint()
    )
);
