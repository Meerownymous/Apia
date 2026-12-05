using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>A unit of work over the stores of one backend, committing through the backend's <see cref="ICommitStep"/>.</summary>
public sealed class StoreBranch(
    IStores stores,
    IIdentities identities,
    IOverrides overrides,
    ICommitStep step)
    : IBranch
{
    private readonly IStagings stagings = new BranchStagings(identities);

    public IRecall Recall()
        => new ComposedRecall(new StagedVaults(stores, stagings, identities), overrides);

    public Task Save<T>(T entity)
    {
        stagings.Entries<T>().Latest.Hold(entity);
        return Task.CompletedTask;
    }

    public Task Delete<T>(Guid id)
    {
        Remove(stagings.Entries<T>(), id);
        return Task.CompletedTask;
    }

    public Task<OneOf<Committed, Stale>> Commit() => step.Outcome(stagings);

    private static void Remove<T>(Staged<T> staged, Guid id)
    {
        staged.Latest.Drop(id);
        staged.Removed.Add(id);
    }
}
