using Apia.Memory.Vault;
using Apia.Query;

namespace Apia.Memory;

/// <summary>
/// What a memory gives back: everything it holds, asked as a query or read through a vault. What a use
/// case that only reads is handed, and what a branch hands one that writes, so every decision a
/// writing use case takes is one its commit can protect. It writes nothing and opens no unit of work —
/// see docs/adr/0007-writing-has-its-own-entry.md.
/// </summary>
public interface IRecall
{
    /// <summary>
    /// The results of the given aggregate query. A backend override registered for the query answers
    /// it; otherwise the query answers itself, reading through this recall by way of the vaults of the
    /// entity types it named, and a read beyond them fails, naming the query and the type.
    /// </summary>
    IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query);

    /// <summary>
    /// The single computed result of the given projection query. A backend override registered for the
    /// query answers it; otherwise the query answers itself, reading through this recall by way of the
    /// vaults of the entity types it named, and a read beyond them fails, naming the query and the type.
    /// </summary>
    Task<T> Projection<T>(IProjectionQuery<T> query);

    /// <summary>Read access to the entities of type T.</summary>
    IVault<T> Vault<T>();
}
