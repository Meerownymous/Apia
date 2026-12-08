using Apia.Identity;
using Apia.Memory;
using Apia.Query;

namespace Apia.Postgres;

/// <summary>
/// A schema of the database at a connection string as a storage, shared by every memory built in it, with the
/// settings of <see cref="PostgresMemory"/> composed from a connection string.
/// </summary>
public sealed class PostgresStorage(string connection, string schema, IWarps warps) : IStorage
{
    /// <summary>Marten's default schema, whose memories answer every query by its own implementation.</summary>
    public PostgresStorage(string connection)
        : this(connection, new EmptyWarps())
    {
    }

    /// <summary>The given schema, whose memories answer every query by its own implementation.</summary>
    public PostgresStorage(string connection, string schema)
        : this(connection, schema, new EmptyWarps())
    {
    }

    /// <summary>Marten's default schema with the warps for its queries.</summary>
    public PostgresStorage(string connection, IWarps warps)
        : this(connection, "public", warps)
    {
    }

    public IMemory Memory(IIdentities identities) => new PostgresMemory(connection, schema, identities, warps);
}
