using System.Collections.Concurrent;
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
/// <remarks>
/// The warps answer with everything there is: over a scoped memory, they read past its scopes. In a branch, every
/// entity a warp asks its scopes for is read through the branch's recall once, under the id of all zeroes.
/// </remarks>
public sealed class WarpedMemory(IWarps warps, IMemory inner)
    : MemoryEnvelope(
        () =>
            new WarpedRecall(
                warps,
                inner.Recall(),
                (_, _) => new EmptyScopes()
            ),
        () => new WarpedBranches(warps, inner.Branches())
    )
{
    /// <summary>
    /// The given recall, answering a query through the given warps within the scopes the given function makes of the
    /// recall a query reads and the reads it notes.
    /// </summary>
    private sealed class WarpedRecall(
        IWarps warps,
        IRecall inner,
        Func<IRecall, ConcurrentDictionary<Type, Func<Task>>, IScopes> scopes
    ) : IRecall
    {
        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
            inner.Aggregate(
                new WarpedAggregateQuery<T>(warps, query, scopes)
            );

        public Task<T> Projection<T>(IProjectionQuery<T> query) =>
            inner.Projection(
                new WarpedProjectionQuery<T>(warps, query, scopes)
            );

        public IEntities<T> Entities<T>() => inner.Entities<T>();
    }

    /// <summary>The given query, answering through the given warps, or by itself, and printing as it does.</summary>
    private sealed class WarpedAggregateQuery<T>(
        IWarps warps,
        IAggregateQuery<T> query,
        Func<IRecall, ConcurrentDictionary<Type, Func<Task>>, IScopes> scopes
    )
        : AggregateQueryEnvelope<T>(recall =>
            Results(
                warps,
                query,
                new WarpedRecall(warps, recall, scopes),
                scopes
            )
        )
    {
        public override string ToString() => $"{query}";

        private static async IAsyncEnumerable<T> Results(
            IWarps warps,
            IAggregateQuery<T> query,
            IRecall recall,
            Func<IRecall, ConcurrentDictionary<Type, Func<Task>>, IScopes> scopes
        )
        {
            var reads = new ConcurrentDictionary<Type, Func<Task>>();
            var readNotingScopes = scopes(recall, reads);
            try
            {
                await foreach (var result in
                    warps.Results(query, recall, readNotingScopes)
                        .Match(results => results, _ => query.Results(recall))
                )
                    yield return result;
            }
            finally
            {
                // The results are entities read as well, whether or not the warp asks its scopes for them.
                _ = readNotingScopes.Scope<T>();
                await Sequenced(reads.Values);
            }
        }
    }

    /// <summary>The given query, answering through the given warps, or by itself, and printing as it does.</summary>
    private sealed class WarpedProjectionQuery<T>(
        IWarps warps,
        IProjectionQuery<T> query,
        Func<IRecall, ConcurrentDictionary<Type, Func<Task>>, IScopes> scopes
    )
        : ProjectionQueryEnvelope<T>(recall =>
            Result(
                warps,
                query,
                new WarpedRecall(warps, recall, scopes),
                scopes
            )
        )
    {
        public override string ToString() => $"{query}";

        private static async Task<T> Result(
            IWarps warps,
            IProjectionQuery<T> query,
            IRecall recall,
            Func<IRecall, ConcurrentDictionary<Type, Func<Task>>, IScopes> scopes
        )
        {
            var reads = new ConcurrentDictionary<Type, Func<Task>>();
            var result = await warps.Result(
                query,
                recall,
                scopes(recall, reads)
            ).Match(warpResult => warpResult, _ => query.Result(recall));
            await Sequenced(reads.Values);
            return result;
        }
    }

    /// <summary>
    /// Scopes that cover no entity, noting into the given reads one read through the given recall for each entity they
    /// are asked for.
    /// </summary>
    private sealed class ReadNotingEmptyScopes(IRecall recall, ConcurrentDictionary<Type, Func<Task>> reads) : IScopes
    {
        public OneOf<IScope<T>, None> Scope<T>()
        {
            // An id of all zeroes identifies nothing, so this reads the entities and fetches none.
            reads.TryAdd(typeof(T), () => recall.Entity<T>(Guid.Empty));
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
        public IRecall Recall() =>
            new WarpedRecall(
                warps,
                inner.Recall(),
                (recall, reads) => new ReadNotingEmptyScopes(recall, reads)
            );

        public Task Save<T>(T entity) => inner.Save(entity);

        public Task Delete<T>(Guid id) => inner.Delete<T>(id);

        public Guid Id<T>(T entity) => inner.Id(entity);

        public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();
    }

    /// <summary>The given reads, run one after another.</summary>
    private static async Task Sequenced(IEnumerable<Func<Task>> reads)
    {
        foreach (var read in reads)
            await read();
    }
}
