using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// A unit of work over the stores of one backend, committing through that backend's <see cref="ICommit"/>;
/// a memory hands it out through <c>Branches()</c>.
/// </summary>
public sealed class StoreBranch(
    IStores stores,
    IIdentities identities,
    ICommit commit
)
    : IBranch
{
    private readonly IStagings stagings = new KeyedStagings(identities);

    public IRecall Recall() =>
        new AsRecall(
            new AllStoredAndStagedEntities(stores, stagings)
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

    public Task<OneOf<Committed, Stale>> Commit() => commit.Outcome(stagings);
}
