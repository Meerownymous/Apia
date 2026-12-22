using Apia.Memory;
using Apia.Postgres;
using Apia.Query;
using Marten;

namespace SocialNetwork.Backend;

/// <summary>The social network in a Postgres schema.</summary>
public sealed class PostgresSocialNetworkMemory : MemoryEnvelope
{
    /// <summary>The social network in a schema of a Postgres database, with its own warps.</summary>
    public PostgresSocialNetworkMemory(string connection, string schema)
        : this(
            connection,
            schema,
            documents => new PostgresWarps(documents)
        )
    {
    }

    /// <summary>The social network in a schema of a Postgres database, whose queries warps made of its Marten store answer.</summary>
    public PostgresSocialNetworkMemory(string connection, string schema, Func<IDocumentStore, IWarps> documentsAsWarps)
        : base(
            new PostgresMemory(
                connection,
                schema,
                documentsAsWarps,
                new SocialNetworkBlueprint()
            )
        )
    {
    }
}
