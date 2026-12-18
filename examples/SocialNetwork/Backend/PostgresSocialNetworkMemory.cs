using Apia.Memory;
using Apia.Postgres;
using Apia.Query;

namespace SocialNetwork.Backend;

/// <summary>The social network in a Postgres schema.</summary>
public sealed class PostgresSocialNetworkMemory : MemoryEnvelope
{
    /// <summary>The social network in a schema of a Postgres database, with its own warps.</summary>
    public PostgresSocialNetworkMemory(string connection, string schema)
        : this(
            connection,
            schema,
            new PostgresWarps(connection, schema)
        )
    {
    }

    /// <summary>The social network in a schema of a Postgres database, whose queries the warps answer.</summary>
    public PostgresSocialNetworkMemory(string connection, string schema, IWarps warps)
        : base(
            new PostgresMemory(
                connection,
                schema,
                warps,
                new SocialNetworkBlueprint()
            )
        )
    {
    }
}
