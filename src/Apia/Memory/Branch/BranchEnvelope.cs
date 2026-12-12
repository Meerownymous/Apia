using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>A branch that answers as the one given.</summary>
public abstract class BranchEnvelope(IBranch inner) : IBranch
{
    public IRecall Recall() => inner.Recall();

    public Task Save<T>(T entity) => inner.Save<T>(entity);

    public Task Delete<T>(Guid id) => inner.Delete<T>(id);

    public Guid Id<T>(T entity) => inner.Id(entity);

    public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();
}
