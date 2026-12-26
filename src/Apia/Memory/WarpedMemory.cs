using System.Collections.Concurrent;
using Apia.Memory.Branch;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Query;
using OneOf;
using EntityReads = System.Collections.Concurrent.ConcurrentDictionary<
    System.Type,
    System.Func<Apia.Memory.IRecall, System.Threading.Tasks.Task>
>;

namespace Apia.Memory;

/// <summary>Memory that answers a query by its warp, if there is one.</summary>
/// <remarks>Scopes added to this memory hold for its warps.</remarks>
// Scopes the given memory has already do not.
public sealed class WarpedMemory : MemoryEnvelope
{
    /// <summary>Memory whose recall and branches use the same warps.</summary>
    public WarpedMemory(IWarps warps, IMemory inner) : this(warps, warps, inner) { }

    /// <summary>Memory whose recall and branches use warps of their own.</summary>
    public WarpedMemory(IWarps recallWarps, IWarps branchWarps, IMemory inner)
        : this(recallWarps, branchWarps, inner, new ConcurrentDictionary<Type, EntityReads>())
    {
    }

    // A scoped memory is made for each request, so it shares what is known of the warps.
    private WarpedMemory(IWarps recallWarps, IWarps branchWarps, IMemory inner, ConcurrentDictionary<Type, EntityReads> knownReads)
        : base(
            () => new WarpedRecall(recallWarps, inner.Recall()),
            () =>
                new WarpedMemorizing(
                    new ReadNotingWarps(branchWarps, knownReads),
                    inner.Memorizing()
                ),
            scopes =>
                new WarpedMemory(
                    new ScopedWarps(recallWarps, scopes),
                    new ScopedWarps(branchWarps, scopes),
                    inner.Scoped(scopes),
                    knownReads
                )
        )
    {
    }

    /// <summary>Recall that answers a query by its warp, if there is one.</summary>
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

    /// <summary>Aggregate query, answered by its warp if there is one.</summary>
    private sealed class WarpedAggregateQuery<T>(IWarps warps, IAggregateQuery<T> query) : IAggregateQuery<T>
    {
        public IAsyncEnumerable<T> Results(IRecall recall) =>
            Results(
                warps,
                query,
                new WarpedRecall(warps, recall)
            );

        public OneOf<IAsyncEnumerable<T>, None> Results<TTerms>(
            IAggregateWarp<TTerms, T> warp,
            IRecall recall,
            IScopes precedingScopes
        ) =>
            // If a memory beneath this one has a warp for the query, that warp answers within the scopes given here.
            query.Results(
                warp,
                new WarpedRecall(warps, recall),
                precedingScopes
            );

        public override string ToString() => $"{query}";

        private static async IAsyncEnumerable<T> Results(IWarps warps, IAggregateQuery<T> query, IRecall recall)
        {
            await foreach (var result in
                warps.Results(query, recall, new EmptyScopes())
                    .Match(results => results, _ => query.Results(recall))
            )
                yield return result;
        }
    }

    /// <summary>Projection query, answered by its warp if there is one.</summary>
    private sealed class WarpedProjectionQuery<T>(IWarps warps, IProjectionQuery<T> query) : IProjectionQuery<T>
    {
        public Task<T> Result(IRecall recall) =>
            Result(
                warps,
                query,
                new WarpedRecall(warps, recall)
            );

        public OneOf<Task<T>, None> Result<TTerms>(
            IProjectionWarp<TTerms, T> warp,
            IRecall recall,
            IScopes precedingScopes
        ) =>
            // If a memory beneath this one has a warp for the query, that warp answers within the scopes given here.
            query.Result(
                warp,
                new WarpedRecall(warps, recall),
                precedingScopes
            );

        public override string ToString() => $"{query}";

        private static async Task<T> Result(IWarps warps, IProjectionQuery<T> query, IRecall recall) => await
            warps.Result(query, recall, new EmptyScopes())
                .Match(result => result, _ => query.Result(recall));
    }

    /// <summary>Memorizing whose branches answer a query by its warp, if there is one.</summary>
    private sealed class WarpedMemorizing(IWarps warps, IMemorizing inner)
        : MemorizingEnvelope(() =>
            new WarpedBranch(
                warps,
                inner.NewBranch()
            )
        );

    /// <summary>Branch that answers a query by its warp, if there is one.</summary>
    private sealed class WarpedBranch(IWarps warps, IBranch inner)
        : BranchEnvelope(
            inner,
            () =>
                new WarpedRecall(
                    warps,
                    inner.Recall()
                ),
            inner.Commit
        );

    /// <summary>Warps that read the entities they answer from through the recall first.</summary>
    // Revisions noted after the answer could be newer than it.
    private sealed class ReadNotingWarps(IWarps inner, ConcurrentDictionary<Type, EntityReads> knownReads) : IWarps
    {
        public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes)
        {
            var firstReads = new EntityReads();
            return knownReads.TryGetValue(
                Kind(query),
                out var reads
            )
                ? OneOf<IAsyncEnumerable<T>, None>.FromT0(
                    Streamed(() => CurrentAnswer(Answer, recall, scopes, reads))
                )
                : inner.Results(query, recall, new ReadNotingScopes(scopes, firstReads))
                    .Match(
                        results =>
                            OneOf<IAsyncEnumerable<T>, None>.FromT0(
                                Streamed(() =>
                                    LearnedAnswer(
                                        ResultsRead(
                                            results,
                                            new ReadNotingScopes(scopes, firstReads)
                                        ),
                                        firstReads,
                                        Answer,
                                        Kind(query),
                                        recall,
                                        scopes
                                    )
                                )
                            ),
                        none => none
                    );

            async Task<List<T>> Answer(IScopes notingScopes) => await
                ResultsRead(
                    inner.Results(query, recall, notingScopes)
                        .Match(results => results, _ => query.Results(recall)),
                    notingScopes
                );
        }

        public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes)
        {
            var firstReads = new EntityReads();
            return knownReads.TryGetValue(
                Kind(query),
                out var reads
            )
                ? OneOf<Task<T>, None>.FromT0(
                    CurrentAnswer(Answer, recall, scopes, reads)
                )
                : inner.Result(query, recall, new ReadNotingScopes(scopes, firstReads))
                    .Match(
                        result =>
                            OneOf<Task<T>, None>.FromT0(
                                LearnedAnswer(
                                    result,
                                    firstReads,
                                    Answer,
                                    Kind(query),
                                    recall,
                                    scopes
                                )
                            ),
                        none => none
                    );

            async Task<T> Answer(IScopes notingScopes) => await
                inner.Result(query, recall, notingScopes)
                    .Match(result => result, _ => query.Result(recall));
        }

        /// <summary>Results of an aggregate, their scope asked for.</summary>
        // The results are entities that are read too, even if the warp never asks for their scope.
        private static async Task<List<T>> ResultsRead<T>(IAsyncEnumerable<T> results, IScopes notingScopes)
        {
            _ = notingScopes.Scope<T>();
            return await results.ToListAsync();
        }

        private static async IAsyncEnumerable<T> Streamed<T>(Func<Task<List<T>>> results)
        {
            foreach (var result in await results())
                yield return result;
        }

        /// <summary>Answer of a warp whose reads were unknown.</summary>
        private async Task<TAnswer> LearnedAnswer<TAnswer>(
            Task<TAnswer> firstAnswer,
            EntityReads firstReads,
            Func<IScopes, Task<TAnswer>> scopesAsAnswer,
            Type queryKind,
            IRecall recall,
            IScopes scopes
        )
        {
            // Waits without throwing. A warp that failed fails again below, once its reads are noted.
            await Task.WhenAny(firstAnswer);
            var reads = knownReads.GetOrAdd(queryKind, firstReads);
            // A warp that asked for no scope read through its recall alone, which has noted that already.
            return await (
                firstAnswer.IsCompletedSuccessfully && firstReads.IsEmpty
                    ? firstAnswer
                    : CurrentAnswer(scopesAsAnswer, recall, scopes, reads)
            );
        }

        /// <summary>Answer as it is once every read is noted.</summary>
        private static async Task<TAnswer> CurrentAnswer<TAnswer>(
            Func<IScopes, Task<TAnswer>> scopesAsAnswer,
            IRecall recall,
            IScopes scopes,
            EntityReads reads
        )
        {
            Task<TAnswer> answer;
            int notedCount;
            do
            {
                notedCount = await NoteReads(reads, recall);
                answer = scopesAsAnswer(
                    new ReadNotingScopes(scopes, reads)
                );
                // Waits without throwing, for a failure depends on what the warp read too.
                await Task.WhenAny(answer);
            } while (reads.Count > notedCount);
            return await answer;
        }

        /// <summary>Class of the query.</summary>
        // Queries of one class have the same warp. Inside another memory they arrive wrapped, and then share a class
        // with every query of the same result.
#pragma warning disable STRICT1022
        private static Type Kind(object query) => query.GetType();
#pragma warning restore STRICT1022

        /// <summary>Reads each entity through the recall and gives their number.</summary>
        private static async Task<int> NoteReads(EntityReads reads, IRecall recall)
        {
            var entityReads = reads.Values.ToList();
            foreach (var read in entityReads)
                await read(recall);
            return entityReads.Count;
        }
    }

    /// <summary>Scopes that note a read of each entity they are asked for.</summary>
    private sealed class ReadNotingScopes(IScopes inner, EntityReads reads) : IScopes
    {
        public OneOf<IScope<T>, None> Scope<T>()
        {
            // No entity has an id of all zeroes, so this counts as a read of the entities and fetches none.
            reads.TryAdd(typeof(T), recall =>
                recall.Entities<T>()
                    .Entity(Guid.Empty)
            );
            return inner.Scope<T>();
        }
    }
}
