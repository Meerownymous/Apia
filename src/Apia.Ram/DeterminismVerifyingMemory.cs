using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Memory;
using Apia.Query;
using OneOf;

namespace Apia.Ram;

/// <summary>
/// The given memory, whose recall and every branch of it ask a query twice within one turn of the given guard where the
/// given kinds note its kind as new, and throw where the two answers differ.
/// </summary>
/// <remarks>
/// The answers are compared as a multiset for an aggregate's results and as JSON in order for a projection's result. A
/// query nested in a query is asked twice along with it. An answer that shows no values, such as a blob, passes. A
/// query that throws the first time throws as it does; one that throws the second time throws an
/// InvalidOperationException naming the query.
/// </remarks>
public sealed class DeterminismVerifyingMemory(IGuard guard, IQueryKinds kinds, IMemory inner)
    : MemoryEnvelope(
        () => new DeterminismVerifyingRecall(guard, kinds, inner.Recall()),
        () => new DeterminismVerifyingBranches(guard, kinds, inner.Branches())
    )
{
    /// <summary>The given recall, answering a query of a new kind by asking it twice.</summary>
    private sealed class DeterminismVerifyingRecall(IGuard guard, IQueryKinds kinds, IRecall inner) : IRecall
    {
        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
            inner.Aggregate(
                new DeterminismVerifyingAggregateQuery<T>(guard, kinds, query)
            );

        public Task<T> Projection<T>(IProjectionQuery<T> query) =>
            inner.Projection(
                new DeterminismVerifyingProjectionQuery<T>(guard, kinds, query)
            );

        public IEntities<T> Entities<T>() => inner.Entities<T>();
    }

    /// <summary>The given branches, whose recalls answer a query of a new kind by asking it twice.</summary>
    private sealed class DeterminismVerifyingBranches(IGuard guard, IQueryKinds kinds, IBranches inner)
        : BranchesEnvelope(() =>
            new DeterminismVerifyingBranch(
                guard,
                kinds,
                inner.Branch()
            )
        );

    /// <summary>The given branch, whose recall answers a query of a new kind by asking it twice.</summary>
    private sealed class DeterminismVerifyingBranch(IGuard guard, IQueryKinds kinds, IBranch inner) : IBranch
    {
        public IRecall Recall() => new DeterminismVerifyingRecall(guard, kinds, inner.Recall());

        public Task Save<T>(T entity) => inner.Save(entity);

        public Task Delete<T>(Guid id) => inner.Delete<T>(id);

        public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();
    }
}
