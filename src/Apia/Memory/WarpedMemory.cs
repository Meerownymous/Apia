using System.Collections.Concurrent;
using Apia.Memory.Blobs;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Query;
using OneOf;
using EntityReads = System.Collections.Concurrent.ConcurrentDictionary<
    System.Type,
    System.Func<Apia.Memory.IRecall, System.Threading.Tasks.Task>
>;

namespace Apia.Memory;

/// <summary>Memory that answers a query with its warp, if it has one.</summary>
/// <remarks>Scopes added to this memory hold for its warps.</remarks>
// Scopes that the given memory already has don't apply to the warps. A branch answers a query without its warp if it has
// changed an entity that the warp reads. A blob and its details count as one entity.
public sealed class WarpedMemory : MemoryEnvelope
{
    /// <summary>Memory with the same warps for its recall and its branches.</summary>
    public WarpedMemory(IWarps warps, IMemory inner) : this(warps, warps, inner) { }

    /// <summary>Memory with separate warps for its recall and its branches.</summary>
    public WarpedMemory(IWarps recallWarps, IWarps branchWarps, IMemory inner)
        : this(recallWarps, branchWarps, inner, new ConcurrentDictionary<Type, EntityReads>())
    {
    }

    private WarpedMemory(IWarps recallWarps, IWarps branchWarps, IMemory inner, ConcurrentDictionary<Type, EntityReads> knownReads)
        : base(
            () => new WarpedRecall(() => recallWarps, inner.Recall()),
            () => new WarpedMemorizing(branchWarps, knownReads, inner.Memorizing()),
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

#pragma warning disable SNIP1022_ClassQuestion
    private static Type ClassOfQuery(object query) =>
        query.GetType();
#pragma warning restore SNIP1022_ClassQuestion

    private static Type DetailsOrEntity(Type entity) =>
        entity.GetInterfaces()
            .Append(entity)
            .Where(BelongsToBlob)
            .Select(part => part.GetGenericArguments()[0])
            .FirstOrDefault(entity);

    private static bool BelongsToBlob(Type entity) =>
        entity.IsGenericType
            && new[] { typeof(IBlob<>), typeof(BlobLocation<>), typeof(BlobPiece<>) }
                .Contains(entity.GetGenericTypeDefinition());

    /// <summary>Recall that answers a query with its warp, if it has one.</summary>
    private sealed class WarpedRecall(Func<IWarps> warps, IRecall inner) : IRecall
    {
        public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
            inner.Aggregate(
                new WarpedAggregateQuery<T>(warps(), query)
            );

        public Task<T> Projection<T>(IProjectionQuery<T> query) =>
            inner.Projection(
                new WarpedProjectionQuery<T>(warps(), query)
            );

        public IEntities<T> Entities<T>() => inner.Entities<T>();
    }

    /// <summary>Aggregate query that is answered by its warp, if it has one.</summary>
    private sealed class WarpedAggregateQuery<T>(IWarps warps, IAggregateQuery<T> query) : IAggregateQuery<T>
    {
        public IAsyncEnumerable<T> Results(IRecall recall) =>
            Results(
                warps,
                query,
                new WarpedRecall(() => warps, recall)
            );

        public OneOf<IAsyncEnumerable<T>, None> Results<TTerms>(
            IAggregateWarp<TTerms, T> warp,
            IRecall recall,
            IScopes precedingScopes
        ) =>
            query.Results(
                warp,
                new WarpedRecall(() => warps, recall),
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

    /// <summary>Projection query that is answered by its warp, if it has one.</summary>
    private sealed class WarpedProjectionQuery<T>(IWarps warps, IProjectionQuery<T> query) : IProjectionQuery<T>
    {
        public Task<T> Result(IRecall recall) =>
            Result(
                warps,
                query,
                new WarpedRecall(() => warps, recall)
            );

        public OneOf<Task<T>, None> Result<TTerms>(
            IProjectionWarp<TTerms, T> warp,
            IRecall recall,
            IScopes precedingScopes
        ) =>
            query.Result(
                warp,
                new WarpedRecall(() => warps, recall),
                precedingScopes
            );

        public override string ToString() => $"{query}";

        private static async Task<T> Result(IWarps warps, IProjectionQuery<T> query, IRecall recall) => await
            warps.Result(query, recall, new EmptyScopes())
                .Match(result => result, _ => query.Result(recall));
    }

    /// <summary>Memorizing whose branches answer a query with its warp, if it has one.</summary>
    private sealed class WarpedMemorizing(
        IWarps warps, ConcurrentDictionary<Type, EntityReads> knownReads, IMemorizing inner
    )
        : MemorizingEnvelope(() =>
            new WarpedBranch(
                warps,
                knownReads,
                inner.NewBranch()
            )
        );

    /// <summary>Branch that answers a query with its warp, unless it has changed an entity that the warp reads.</summary>
    private sealed class WarpedBranch(IWarps warps, ConcurrentDictionary<Type, EntityReads> knownReads, IBranch inner)
        : IBranch
    {
        private readonly HashSet<Type> changedEntities = [];

        public IRecall Recall() =>
            new WarpedRecall(
                () =>
                    new ChangeAvoidingWarps(
                        new ReadNotingWarps(warps, knownReads),
                        knownReads,
                        new Lazy<IReadOnlySet<Type>>(ChangedEntities)
                    ),
                inner.Recall()
            );

        public Task Save<T>(T entity)
        {
            Note(typeof(T));
            return inner.Save(entity);
        }

        public Task Delete<T>(Guid id)
        {
            Note(typeof(T));
            return inner.Delete<T>(id);
        }

        public Guid Id<T>(T entity) => inner.Id(entity);

        public Task<OneOf<Committed, Stale>> Commit() => inner.Commit();

        private void Note(Type changed)
        {
            lock (changedEntities)
                changedEntities.Add(changed);
        }

        private IReadOnlySet<Type> ChangedEntities()
        {
            lock (changedEntities)
                return changedEntities.Select(DetailsOrEntity)
                    .ToHashSet();
        }
    }

    /// <summary>Warps that leave a query to itself if its warp reads a changed entity.</summary>
    // The changes are taken once, at the first answer. A commit that asks again then decides as before.
    private sealed class ChangeAvoidingWarps(
        IWarps inner,
        ConcurrentDictionary<Type, EntityReads> knownReads,
        Lazy<IReadOnlySet<Type>> changedEntities
    )
        : IWarps
    {
        public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes) =>
            ReadsChangedEntity(knownReads, changedEntities.Value, query)
                ? new None(typeof(IAggregateQuery<T>))
                : inner.Results(query, recall, scopes)
                    .Match(
                        results =>
                            OneOf<IAsyncEnumerable<T>, None>.FromT0(
                                WarpOrQueryResults(results, query, recall)
                            ),
                        none => none
                    );

        public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes) =>
            ReadsChangedEntity(knownReads, changedEntities.Value, query)
                ? new None(typeof(IProjectionQuery<T>))
                : inner.Result(query, recall, scopes)
                    .Match(
                        result =>
                            OneOf<Task<T>, None>.FromT0(
                                WarpOrQueryResult(result, query, recall)
                            ),
                        none => none
                    );

        private async IAsyncEnumerable<T> WarpOrQueryResults<T>(
            IAsyncEnumerable<T> warpResults, IAggregateQuery<T> query, IRecall recall
        )
        {
            var readResults = await warpResults.ToListAsync();
            await foreach (
                var result in
                    ReadsChangedEntity(knownReads, changedEntities.Value, query)
                        ? query.Results(recall)
                        : readResults.ToAsyncEnumerable()
            )
                yield return result;
        }

        private async Task<T> WarpOrQueryResult<T>(Task<T> warpResult, IProjectionQuery<T> query, IRecall recall)
        {
            var result = await warpResult;
            return ReadsChangedEntity(knownReads, changedEntities.Value, query) ? await query.Result(recall) : result;
        }

        private static bool ReadsChangedEntity(
            ConcurrentDictionary<Type, EntityReads> knownReads, IReadOnlySet<Type> changedEntities, object query
        ) =>
            changedEntities.Count > 0
                && knownReads.TryGetValue(
                    ClassOfQuery(query),
                    out var reads
                )
                && reads.Keys
                    .Select(DetailsOrEntity)
                    .Any(changedEntities.Contains);
    }

    /// <summary>Warps that read their entities through the recall before they answer.</summary>
    // If the revisions were noted after the answer, they could be newer than the answer.
    private sealed class ReadNotingWarps(IWarps inner, ConcurrentDictionary<Type, EntityReads> knownReads) : IWarps
    {
        public OneOf<IAsyncEnumerable<T>, None> Results<T>(IAggregateQuery<T> query, IRecall recall, IScopes scopes)
        {
            var firstReads = new EntityReads();
            return knownReads.TryGetValue(
                ClassOfQuery(query),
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
                                    LearnAnswer(
                                        ResultsWithNotedScope(
                                            results,
                                            new ReadNotingScopes(scopes, firstReads)
                                        ),
                                        firstReads,
                                        Answer,
                                        ClassOfQuery(query),
                                        recall,
                                        scopes
                                    )
                                )
                            ),
                        none => none
                    );

            async Task<List<T>> Answer(IScopes notingScopes) => await
                ResultsWithNotedScope(
                    inner.Results(query, recall, notingScopes)
                        .Match(results => results, _ => query.Results(recall)),
                    notingScopes
                );
        }

        public OneOf<Task<T>, None> Result<T>(IProjectionQuery<T> query, IRecall recall, IScopes scopes)
        {
            var firstReads = new EntityReads();
            return knownReads.TryGetValue(
                ClassOfQuery(query),
                out var reads
            )
                ? OneOf<Task<T>, None>.FromT0(
                    CurrentAnswer(Answer, recall, scopes, reads)
                )
                : inner.Result(query, recall, new ReadNotingScopes(scopes, firstReads))
                    .Match(
                        result =>
                            OneOf<Task<T>, None>.FromT0(
                                LearnAnswer(
                                    result,
                                    firstReads,
                                    Answer,
                                    ClassOfQuery(query),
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

        private static async Task<List<T>> ResultsWithNotedScope<T>(IAsyncEnumerable<T> results, IScopes notingScopes)
        {
            _ = notingScopes.Scope<T>();
            return await results.ToListAsync();
        }

        private static async IAsyncEnumerable<T> Streamed<T>(Func<Task<List<T>>> results)
        {
            foreach (var result in await results())
                yield return result;
        }

        private async Task<TAnswer> LearnAnswer<TAnswer>(
            Task<TAnswer> firstAnswer,
            EntityReads firstReads,
            Func<IScopes, Task<TAnswer>> scopesAsAnswer,
            Type queryKind,
            IRecall recall,
            IScopes scopes
        )
        {
            await WaitWithoutThrowing(firstAnswer);
            var reads = knownReads.GetOrAdd(queryKind, firstReads);
            return await (
                firstAnswer.IsCompletedSuccessfully && firstReads.IsEmpty
                    ? firstAnswer
                    : CurrentAnswer(scopesAsAnswer, recall, scopes, reads)
            );
        }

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
                notedCount = await RepeatReads(reads, recall);
                answer = scopesAsAnswer(new ReadNotingScopes(scopes, reads));
                await WaitWithoutThrowing(answer);
            } while (reads.Count > notedCount);
            return await answer;
        }

        private static Task WaitWithoutThrowing(Task answer) => Task.WhenAny(answer);

        private static async Task<int> RepeatReads(EntityReads reads, IRecall recall)
        {
            var entityReads = reads.Values.ToList();
            foreach (var read in entityReads)
                await read(recall);
            return entityReads.Count;
        }
    }

    /// <summary>Scopes that note a read for each entity they are asked for.</summary>
    private sealed class ReadNotingScopes(IScopes inner, EntityReads reads) : IScopes
    {
        public OneOf<IScope<T>, None> Scope<T>()
        {
            reads.TryAdd(
                typeof(T),
                recall =>
                    recall.Entities<T>()
                        .Entity(Guid.Empty)
            );
            return inner.Scope<T>();
        }
    }
}
