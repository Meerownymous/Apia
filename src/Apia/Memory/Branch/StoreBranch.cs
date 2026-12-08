using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// A unit of work over the stores of one backend, remembering the questions it asks and committing through that
/// backend's <see cref="ICommitStep"/> once they are asked again; a memory hands it out through <c>Branches()</c>.
/// </summary>
public sealed class StoreBranch(
    IStores stores,
    IIdentities identities,
    IWarps warps,
    ICommitStep step
)
    : IBranch
{
    private readonly IStagings stagings = new BranchStagings(identities);

    public IRecall Recall() => new RememberingRecall(stores, stagings, identities, warps);

    public Task Save<T>(T entity)
    {
        stagings.Entries<T>().Latest
            .Hold(entity);
        return Task.CompletedTask;
    }

    public Task Delete<T>(Guid id)
    {
        Remove(stagings.Entries<T>(), id);
        return Task.CompletedTask;
    }

    public Task<OneOf<Committed, Stale>> Commit() =>
        new ConfirmedCommitStep(stores, step)
            .Outcome(stagings);

    private static void Remove<T>(Staged<T> staged, Guid id)
    {
        staged.Latest.Drop(id);
        staged.Removed.Add(id);
    }
}
