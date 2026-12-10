using Apia.Memory.Branch.Commit;
using Apia.Memory.Branch;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Memory;
using Apia.Query;
using OneOf;

namespace Apia.Ram;

/// <summary>
/// The given memory, whose recall and every branch of it ask each query twice within one turn of the given guard, and
/// throw where the two answers differ.
/// </summary>
/// <remarks>
/// The answers are compared as a commit compares them: an aggregate's results as a multiset, a projection's result as
/// its JSON in order. A query nested in a query is asked twice along with it. An answer that shows no values, such as a
/// blob, passes. A query that throws the first time throws as it does; one that throws the second time throws an
/// InvalidOperationException naming the query. The recall of a branch reads the staged changes as they were when the
/// query began, and notes each query as one question.
/// </remarks>
public sealed class DeterminismVerifyingMemory(IGuard guard, IMemory inner)
    : MemoryEnvelope(
        () => new DeterminismVerifyingRecall(guard, inner.Recall()),
        () => new DeterminismVerifyingBranches(guard, inner.Branches())
    )
{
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

        public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();
    }
}
