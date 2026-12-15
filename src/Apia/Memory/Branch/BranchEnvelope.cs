using Apia.Memory.Branch.Commit;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>A branch that answers as the one the given function makes on first use, and commits as the other does.</summary>
public abstract class BranchEnvelope(Func<IBranch> inner, Func<Task<OneOf<Committed, Stale>>> commit) : IBranch
{
    private readonly Lazy<IBranch> made = new(inner);

    /// <summary>A branch that answers as the given one, and commits as the function does.</summary>
    public BranchEnvelope(IBranch inner, Func<Task<OneOf<Committed, Stale>>> commit) : this(() => inner, commit) { }

    /// <summary>A branch that answers as the one given.</summary>
    public BranchEnvelope(IBranch inner) : this(inner, inner.Commit) { }

    /// <summary>A branch that the given function makes on first use.</summary>
    public BranchEnvelope(Func<IBranch> inner)
        : this(
            new Lazy<IBranch>(inner)
        )
    {
    }

    private BranchEnvelope(Lazy<IBranch> inner) : this(() => inner.Value, () => inner.Value.Commit()) { }

    public IRecall Recall() =>
        made.Value
            .Recall();

    public Task Save<T>(T entity) =>
        made.Value
            .Save(entity);

    public Task Delete<T>(Guid id) =>
        made.Value
            .Delete<T>(id);

    public Guid Id<T>(T entity) =>
        made.Value
            .Id(entity);

    public Task<OneOf<Committed, Stale>> Commit() => commit();
}
