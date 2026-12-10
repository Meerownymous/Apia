using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Linq.Expressions;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch;

/// <summary>
/// The recall of the given stores with what is staged over them, noting every query and every stream of entities in
/// the stagings, each as a question with its answer.
/// </summary>
public sealed class QuestionNotingRecall(IStores stores, IStagings stagings) : IRecall
{
    public async IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query)
    {
        // Read before the query runs, so a commit landing while it runs shows as a newer version.
        var versions = await TypeVersions(stores);
        var opened = new ConcurrentBag<Type>();
        var beside = stagings.Snapshot();
        var results = await query
            .Results(
                Recall(stores, beside, opened)
            )
            .ToListAsync();
        stagings.Note(
            new AskedQuestion(
                new ChangedAnswer($"{query}"),
                recall =>
                    Fingerprint(
                        query.Results(recall)
                    ),
                await Fingerprint(
                    results.ToAsyncEnumerable()
                ),
                beside,
                versions,
                opened.ToHashSet()
            )
        );
        foreach (var result in results)
            yield return result;
    }

    public async Task<T> Projection<T>(IProjectionQuery<T> query)
    {
        // Read before the query runs, so a commit landing while it runs shows as a newer version.
        var versions = await TypeVersions(stores);
        var opened = new ConcurrentBag<Type>();
        var beside = stagings.Snapshot();
        var result = await query.Result(
            Recall(stores, beside, opened)
        );
        stagings.Note(
            new AskedQuestion(
                new ChangedAnswer($"{query}"),
                async recall =>
                    Fingerprint(
                        await query.Result(recall)
                    ),
                Fingerprint(result),
                beside,
                versions,
                opened.ToHashSet()
            )
        );
        return result;
    }

    public IEntities<T> Entities<T>() =>
        new ConditionResolvingEntities<T>(
            new ConditionVerifyingEntities<T>(
                new QuestionAskingEntities<T>(
                    this,
                    new AllStoredAndStagedEntities(stores, stagings)
                        .Entities<T>()
                )
            )
        );

    /// <summary>The stores with these stagings over them, noting every type that is opened.</summary>
    private static IRecall Recall(IStores stores, IStagings beside, IProducerConsumerCollection<Type> opened) =>
        new TypeNotingRecall(
            new AsRecall(
                new AllStoredAndStagedEntities(stores, beside)
            ),
            new EmptyWarps(),
            opened
        );

    /// <summary>Every version of every type the stores hold.</summary>
    private static async Task<IReadOnlyCollection<TypeVersion>> TypeVersions(IStores stores) => await
        stores
            .Store<TypeVersion>()
            .All()
            .ToListAsync();

    /// <summary>The sum of the results' fingerprints, the same in whatever order they come.</summary>
    private static async Task<UInt128> Fingerprint<T>(IAsyncEnumerable<T> results) => await
        results.AggregateAsync(
            UInt128.Zero,
            (sum, result) => unchecked(sum + Fingerprint(result))
        );

    /// <summary>The fingerprint of the result: the id of the values it shows, as a number.</summary>
    private static UInt128 Fingerprint<T>(T result) =>
        BinaryPrimitives.ReadUInt128BigEndian(
            new ShownValuesIdentity<T>()
                .Of(result)
                .ToByteArray()
        );

    /// <summary>The given entities, streamed as queries of the given recall.</summary>
    private sealed class QuestionAskingEntities<T>(IRecall asked, IEntities<T> inner) : IEntities<T>
    {
        public Task<OneOf<T, NotFound>> Entity(Guid id) => inner.Entity(id);

        public IAsyncEnumerable<T> All() => asked.Aggregate(new AllEntitiesQuery<T>());

        public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
            asked.Aggregate(
                new MatchingEntitiesQuery<T>(conditions)
            );
    }
}
