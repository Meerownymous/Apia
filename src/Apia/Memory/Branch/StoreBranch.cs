using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// A unit of work over the stores of one backend, committing through that backend's <see cref="ICommitStep"/>;
/// a memory hands it out through <c>Branches()</c>.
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

    public IRecall Recall() =>
        new AsRecall(
            new AllStagedEntities(stores, stagings),
            warps
        );

    public Task Save<T>(T entity)
    {
        stagings.Staging<T>()
            .Save(entity);
        return Task.CompletedTask;
    }

    public Task Delete<T>(Guid id)
    {
        stagings.Staging<T>()
            .Delete(id);
        return Task.CompletedTask;
    }

    public Task<OneOf<Committed, Stale>> Commit() => step.Outcome(stagings);
}
