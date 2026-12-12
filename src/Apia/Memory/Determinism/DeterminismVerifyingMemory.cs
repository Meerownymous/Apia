using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Memory;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Determinism;

/// <summary>
/// The given memory, whose recall and every branch of it ask each query twice within one turn of the given guard, and
/// throw where the two answers differ.
/// </summary>
/// <remarks>
/// A commit through a branch of it takes a turn of the guard as well, so a commit lands before the first ask of a query
/// or after the second.
/// The answers are compared as a multiset for an aggregate's results and as JSON in order for a projection's result. A
/// query nested in a query is asked twice along with it. An answer that shows no values, such as a blob, passes. A
/// query that throws the first time throws as it does; one that throws the second time throws an
/// InvalidOperationException naming the query.
/// </remarks>
public sealed class DeterminismVerifyingMemory(IGuard guard, IMemory inner)
    : MemoryEnvelope(
        () => new DeterminismVerifyingRecall(guard, inner.Recall()),
        () => new DeterminismVerifyingBranches(guard, inner.Branches())
    )
{
    /// <summary>The given memory, verified within turns of a guard that lets one piece of work run at a time.</summary>
    public DeterminismVerifyingMemory(IMemory inner)
        : this(
            new ProcessGuard(
                new SemaphoreSlim(1, 1)
            ),
            inner
        )
    {
    }

    /// <summary>The given recall, answering each query by asking it twice.</summary>
    private sealed class DeterminismVerifyingRecall(IGuard guard, IRecall inner) : IRecall
    {
        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
            inner.Aggregate(
                new DeterminismVerifyingAggregateQuery<T>(guard, query)
            );

        public Task<T> Projection<T>(IProjectionQuery<T> query) =>
            inner.Projection(
                new DeterminismVerifyingProjectionQuery<T>(guard, query)
            );

        public IEntities<T> Entities<T>() => inner.Entities<T>();
    }

    /// <summary>The given branches, whose recalls answer each query by asking it twice.</summary>
    private sealed class DeterminismVerifyingBranches(IGuard guard, IBranches inner)
        : BranchesEnvelope(() =>
            new DeterminismVerifyingBranch(
                guard,
                inner.Branch()
            )
        );

    /// <summary>The given branch, whose recall answers each query by asking it twice.</summary>
    private sealed class DeterminismVerifyingBranch(IGuard guard, IBranch inner) : IBranch
    {
        public IRecall Recall() => new DeterminismVerifyingRecall(guard, inner.Recall());

        public Task Save<T>(T entity) => inner.Save(entity);

        public Task Delete<T>(Guid id) => inner.Delete<T>(id);

        public Task<OneOf<Committed, Stale>> Commit() => guard.Run(inner.Commit);
    }
}
