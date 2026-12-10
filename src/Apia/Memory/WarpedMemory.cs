using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Query;
using OneOf;

namespace Apia.Memory;

/// <summary>The given memory, its recall and every branch of it answering a query through the given warps, or by the query itself.</summary>
/// <remarks>
/// Every backend's memory and <see cref="Apia.Scope.ScopedMemory"/> lay it around their own, so a composition hands its
/// warps to those. The warps it is given answer with everything there is: laid around a scoped memory by hand, it reads
/// past the scopes.
/// </remarks>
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
                    _ => query.Results(this)
                );

        public Task<T> Projection<T>(IProjectionQuery<T> query) =>
            warps.Result(query, this)
                .Match(
                    result => result,
                    _ => query.Result(this)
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

        public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();
    }
}
