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
/// A memory keeping its entities in Postgres through a Marten store whose id members agree with the
/// identities. It runs as many commits at once as the guard admits: best as wide as the connection
/// pool, narrower where commits of one entity type race.
/// </summary>
public sealed class PostgresMemory : IMemory
{
    private readonly IRecall recall;
    private readonly IBranches branches;

    public PostgresMemory(
        IDocumentStore store, IIdentities identities, IOverrides overrides, IGuard commits)
    {
        recall = new ComposedRecall(new PostgresVaults(store), overrides);
        branches = new PostgresBranches(store, identities, overrides, commits);
    }

    public IRecall Recall() => recall;

    public IBranches Branches() => branches;
}
