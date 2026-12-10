using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>Answers as the given <see cref="IBranch"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class BranchEnvelope(IBranch inner) : IBranch
{
    public IRecall Recall() => inner.Recall();

    public Task Save<T>(T entity) => inner.Save<T>(entity);

    public Task Delete<T>(Guid id) => inner.Delete<T>(id);

    public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();
}
