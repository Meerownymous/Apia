using Apia;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using Apia.Query;
using Marten;

namespace Apia.Postgres;

/// <summary>
/// A memory keeping its entities in Postgres through a Marten store, for production and several instances over
/// one database.
/// </summary>
/// <remarks>
/// Configure the store so that its id members agree with the identities. The guard sets how many commits run at
/// once: as wide as the connection pool carries, narrower where commits of one entity type race. Reads see
/// committed state and run outside the guard.
/// </remarks>
public sealed class PostgresMemory : IMemory
{
    private readonly IRecall recall;
    private readonly IBranches branches;

    /// <summary>A memory over the given document store.</summary>
    public PostgresMemory(
        IDocumentStore store, IIdentities identities, IWarps warps, IGuard commits)
    {
        recall = new ComposedRecall(new PostgresVaults(store), warps);
        branches = new PostgresBranches(store, identities, warps, commits);
    }

    public IRecall Recall() => recall;

    public IBranches Branches() => branches;
}
