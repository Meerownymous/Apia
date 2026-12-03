using Apia;

namespace Apia.Ram;

/// <summary>
/// A memory holding its entities in process. Costs nothing to stand up: the identities of the stored
/// types are the whole configuration. A commit is all or nothing — every staged change is resolved
/// before any store is written, and applying resolved changes in process cannot fail.
/// <para>
/// Racing commits: the commits of one memory take their turn, and a commit holds its turn across both
/// the comparison of what its branch read and the write, so two commits competing for one entity end
/// as one committed and one stale.
/// </para>
/// <para>
/// Reads take that same turn, so a read waits for a running commit and sees every entity type as it
/// stood before the commit or as it stands after, never one type changed and another not.
/// </para>
/// </summary>
public sealed class RamMemory : IMemory
{
    private readonly IMemory memory;

    public RamMemory(IIdentities identities, IOverrides overrides)
    {
        var stores = new RamStores(identities);
        var turn = new ProcessTurn(new SemaphoreSlim(1, 1));
        var queued = new QueuedStores(turn, stores);
        memory = new Memory(
            new StoreVaults(queued),
            new StoreBranches(
                queued,
                identities,
                overrides,
                new QueuedCommitStep(turn, new StoreCommitStep(stores))),
            overrides);
    }

    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) where T : notnull => memory.Aggregate(query);

    public Task<T> Projection<T>(IProjectionQuery<T> query) where T : notnull => memory.Projection(query);

    public IVault<T> Vault<T>() where T : notnull => memory.Vault<T>();

    public IBranch Branch() => memory.Branch();
}
