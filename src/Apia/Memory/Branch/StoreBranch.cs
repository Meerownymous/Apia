using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>A branch over the given stores, writing through the given commit.</summary>
public sealed class StoreBranch(
    IStores stores,
    IIdentities identities,
    ICommit commit
)
    : IBranch
{
    private readonly IStagings stagings = new KeyedStagings(identities);

    public IRecall Recall() => new QuestionNotingRecall(stores, stagings);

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

    public Task<OneOf<Committed, Stale>> Commit() =>
        new AnswerConfirmingCommit(stores, commit)
            .Outcome(stagings);
}
