using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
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
            inner.Aggregate(
                new WarpedAggregateQuery<T>(warps, query)
            );

        public Task<T> Projection<T>(IProjectionQuery<T> query) =>
            inner.Projection(
                new WarpedProjectionQuery<T>(warps, query)
            );

        public IEntities<T> Entities<T>() => inner.Entities<T>();
    }

    /// <summary>The given query, answering through the given warps, or by itself, and printing as it does.</summary>
    private sealed class WarpedAggregateQuery<T>(IWarps warps, IAggregateQuery<T> query)
        : AggregateQueryEnvelope<T>(recall =>
            Results(
                warps,
                query,
                new WarpedRecall(warps, recall)
            )
        )
    {
        public override string ToString() => $"{query}";

        private static async IAsyncEnumerable<T> Results(IWarps warps, IAggregateQuery<T> query, IRecall recall)
        {
            await Read(recall, scopes => scopes.Covers<T>() || warps.Bypasses(query, scopes));
            await foreach (var result in
                warps.Results(query, recall, new AlwaysTrue<T>())
                    .Match(results => results, _ => query.Results(recall))
            )
                yield return result;
        }
    }

    /// <summary>The given query, answering through the given warps, or by itself, and printing as it does.</summary>
    private sealed class WarpedProjectionQuery<T>(IWarps warps, IProjectionQuery<T> query)
        : ProjectionQueryEnvelope<T>(recall =>
            Result(
                warps,
                query,
                new WarpedRecall(warps, recall)
            )
        )
    {
        public override string ToString() => $"{query}";

        private static async Task<T> Result(IWarps warps, IProjectionQuery<T> query, IRecall recall)
        {
            await Read(recall, scopes => warps.Bypasses(query, scopes));
            return await warps.Result(query, recall)
                .Match(result => result, _ => query.Result(recall));
        }
    }

    /// <summary>Scopes that cover no entity, noting a read through the given recall of each one they are asked for.</summary>
    private sealed class ReadNotingScopes(IRecall recall, ICollection<Func<Task>> reads) : IScopes
    {
        public OneOf<IScope<T>, None> Scope<T>()
        {
            // An id of all zeroes identifies nothing, so this reads the entities and fetches none.
            reads.Add(() => recall.Entity<T>(Guid.Empty));
            return new None(typeof(T));
        }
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

    /// <summary>Reads through the recall every entity the given function asks scopes for.</summary>
    private static async Task Read(IRecall recall, Func<IScopes, bool> bypasses)
    {
        var reads = new List<Func<Task>>();
        bypasses(
            new ReadNotingScopes(recall, reads)
        );
        foreach (var read in reads)
            await read();
    }
}
