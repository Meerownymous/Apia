using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Query;
using OneOf;

namespace Apia.Memory;

/// <summary>
/// The given memory, its recall and every branch of it answering a query through the given warps, or by the query
/// itself.
/// </summary>
/// <remarks>The warps answer with everything there is: over a scoped memory, they read past its scopes.</remarks>
public sealed class WarpedMemory(IWarps warps, IMemory inner)
    : MemoryEnvelope(
        () => new WarpedRecall(warps, inner.Recall()),
        () => new WarpedBranches(warps, inner.Branches())
    )
{
    /// <summary>The given recall, answering a query through the given warps.</summary>
    private sealed class WarpedRecall(IWarps warps, IRecall inner) : IRecall
    {
        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
            warps.Results(query, this, new AlwaysTrue<T>())
                .Match(
                    results => results,
                    _ =>
                        inner.Aggregate(
                            new RecallDecoratingAggregateQuery<T>(recall => new WarpedRecall(warps, recall), query)
                        )
                );

        public Task<T> Projection<T>(IProjectionQuery<T> query) =>
            warps.Result(query, this)
                .Match(
                    result => result,
                    _ =>
                        inner.Projection(
                            new RecallDecoratingProjectionQuery<T>(recall => new WarpedRecall(warps, recall), query)
                        )
                );

        public IEntities<T> Entities<T>() => inner.Entities<T>();
    }

    /// <summary>The given branches, whose recalls answer a query through the given warps.</summary>
    private sealed class WarpedBranches(IWarps warps, IBranches inner)
        : BranchesEnvelope(() =>
            new WarpedBranch(
                warps,
                inner.Branch()
            )
        );

    /// <summary>The given branch, whose recall answers a query through the given warps.</summary>
    private sealed class WarpedBranch(IWarps warps, IBranch inner) : IBranch
    {
        public IRecall Recall() => new WarpedRecall(warps, inner.Recall());

        public Task Save<T>(T entity) => inner.Save(entity);

        public Task Delete<T>(Guid id) => inner.Delete<T>(id);

        public Guid Id<T>(T entity) => inner.Id(entity);

        public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();
    }
}
