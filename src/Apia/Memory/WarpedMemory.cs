using System.Collections.Concurrent;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Query;
using OneOf;

namespace Apia.Memory;

/// <summary>The given memory, where a query is answered by its warp if there is one.</summary>
/// <remarks>Scopes added to this memory hold for its warps.</remarks>
// Scopes that the given memory has already do not.
public sealed class WarpedMemory(IWarps recallWarps, IWarps branchWarps, IMemory inner)
    : MemoryEnvelope(
        () =>
            new WarpedRecall(
                recallWarps,
                inner.Recall(),
                (_, _) => new EmptyScopes()
            ),
        () => new WarpedMemorizing(branchWarps, inner.Memorizing()),
        scopes =>
            new WarpedMemory(
                new ScopedWarps(recallWarps, scopes),
                new ScopedWarps(branchWarps, scopes),
                inner.Scoped(scopes)
            )
    )
{
    /// <summary>The given memory, whose recall and branches use the same warps.</summary>
    public WarpedMemory(IWarps warps, IMemory inner) : this(warps, warps, inner) { }

    /// <summary>The given recall, where a query is answered by its warp if there is one.</summary>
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

    /// <summary>The given query, answered by its warp if there is one.</summary>
    private sealed class WarpedAggregateQuery<T>(
        IWarps warps,
        IAggregateQuery<T> query,
        Func<IRecall, ConcurrentDictionary<Type, Func<Task>>, IScopes> scopes
    ) : IAggregateQuery<T>
    {
        public IAsyncEnumerable<T> Results(IRecall recall) =>
            Results(
                warps,
                query,
                new WarpedRecall(warps, recall, scopes),
                scopes
            );

        public OneOf<IAsyncEnumerable<T>, None> Results<TTerms>(
            IAggregateWarp<TTerms, T> warp,
            IRecall recall,
            IScopes precedingScopes
        ) =>
            // If a memory beneath this one has a warp for the query, that warp answers within the scopes given here.
            query.Results(
                warp,
                new WarpedRecall(warps, recall, scopes),
                precedingScopes
            );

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
                // The results are entities that were read too, even if the warp never asks for their scope.
                _ = readNotingScopes.Scope<T>();
                await Sequenced(reads.Values);
            }
        }
    }

    /// <summary>The given query, answered by its warp if there is one.</summary>
    private sealed class WarpedProjectionQuery<T>(
        IWarps warps,
        IProjectionQuery<T> query,
        Func<IRecall, ConcurrentDictionary<Type, Func<Task>>, IScopes> scopes
    ) : IProjectionQuery<T>
    {
        public Task<T> Result(IRecall recall) =>
            Result(
                warps,
                query,
                new WarpedRecall(warps, recall, scopes),
                scopes
            );

        public OneOf<Task<T>, None> Result<TTerms>(
            IProjectionWarp<TTerms, T> warp,
            IRecall recall,
            IScopes precedingScopes
        ) =>
            // If a memory beneath this one has a warp for the query, that warp answers within the scopes given here.
            query.Result(
                warp,
                new WarpedRecall(warps, recall, scopes),
                precedingScopes
            );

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

    /// <summary>Scopes that cover no entity and note a read of each entity they are asked for.</summary>
    private sealed class ReadNotingEmptyScopes(IRecall recall, ConcurrentDictionary<Type, Func<Task>> reads) : IScopes
    {
        public OneOf<IScope<T>, None> Scope<T>()
        {
            // No entity has an id of all zeroes, so this counts as a read of the entities and fetches none.
            reads.TryAdd(typeof(T), () =>
                recall.Entities<T>()
                    .Entity(Guid.Empty)
            );
            return new None(typeof(T));
        }
    }

    /// <summary>The given memorizing, whose branches answer a query through its warp.</summary>
    private sealed class WarpedMemorizing(IWarps warps, IMemorizing inner)
        : MemorizingEnvelope(() =>
            new WarpedBranch(
                warps,
                inner.NewBranch()
            )
        );

    /// <summary>The given branch, whose recall answers a query through its warp.</summary>
    private sealed class WarpedBranch(IWarps warps, IBranch inner)
        : BranchEnvelope(
            inner,
            () =>
                new WarpedRecall(
                    warps,
                    inner.Recall(),
                    (recall, reads) => new ReadNotingEmptyScopes(recall, reads)
                ),
            inner.Commit
        );

    /// <summary>The given reads, run one after another.</summary>
    private static async Task Sequenced(IEnumerable<Func<Task>> reads)
    {
        foreach (var read in reads)
            await read();
    }
}
