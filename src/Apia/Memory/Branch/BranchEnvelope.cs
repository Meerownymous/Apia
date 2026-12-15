using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>The branch of the given function, whose recall and commit are those of the other functions.</summary>
public abstract class BranchEnvelope(
    Func<IBranch> inner,
    Func<IRecall> recall,
    Func<Task<OneOf<Committed, Stale>>> commit
)
    : IBranch
{
    /// <summary>The given branch, whose recall and commit the functions give.</summary>
    public BranchEnvelope(IBranch inner, Func<IRecall> recall, Func<Task<OneOf<Committed, Stale>>> commit)
        : this(() => inner, recall, commit)
    {
    }

    /// <summary>A branch that answers as the one given.</summary>
    public BranchEnvelope(IBranch inner) : this(inner, inner.Recall, inner.Commit) { }

    /// <summary>A branch that the given function makes on first use.</summary>
    public BranchEnvelope(Func<IBranch> inner)
        : this(
            new Lazy<IBranch>(inner)
        )
    {
    }

    private BranchEnvelope(Lazy<IBranch> inner)
        : this(
            () => inner.Value,
            () => inner.Value.Recall(),
            () => inner.Value.Commit()
        )
    {
    }

    public IRecall Recall() => recall();

    public Task Save<T>(T entity) =>
        inner()
            .Save(entity);

    public Task Delete<T>(Guid id) =>
        inner()
            .Delete<T>(id);

    public Guid Id<T>(T entity) =>
        inner()
            .Id(entity);

    public Task<OneOf<Committed, Stale>> Commit() => commit();
}
