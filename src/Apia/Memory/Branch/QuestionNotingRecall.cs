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
        var versions = await Versions(stores);
        var opened = new ConcurrentBag<Type>();
        var results = await query
            .Results(
                Observed(opened)
            )
            .ToListAsync();
        await Note(
            new ChangedAnswer($"{query}"),
            new FingerprintQuery<T>(query.Results),
            new FingerprintQuery<T>(_ => results.ToAsyncEnumerable()),
            versions,
            opened
        );
        foreach (var result in results)
            yield return result;
    }

    public async Task<T> Projection<T>(IProjectionQuery<T> query)
    {
        // Read before the query runs, so a commit landing while it runs shows as a newer version.
        var versions = await Versions(stores);
        var opened = new ConcurrentBag<Type>();
        var result = await query.Result(
            Observed(opened)
        );
        await Note(
            new ChangedAnswer($"{query}"),
            new FingerprintQuery<T>(query.Result),
            new FingerprintQuery<T>(_ => Task.FromResult(result)),
            versions,
            opened
        );
        return result;
    }

    public IEntities<T> Entities<T>() =>
        new ConditionResolvingEntities<T>(
            new ConditionVerifyingEntities<T>(
                new QuestionAskingEntities<T>(
                    this,
                    Plain()
                        .Entities<T>()
                )
            )
        );

    /// <summary>Notes a question by the fingerprint of its answer.</summary>
    private async Task Note(
        ChangedAnswer changed,
        IProjectionQuery<string> query,
        IProjectionQuery<string> answer,
        IReadOnlyCollection<TypeVersion> versions,
        IReadOnlyCollection<Type> opened
    ) =>
        stagings.Note(
            new AskedQuestion(
                changed,
                query.Result,
                await answer.Result(
                    Plain()
                ),
                stagings.Snapshot(),
                versions,
                opened
            )
        );

    /// <summary>The stores with what is staged over them, a query answering by itself.</summary>
    private IRecall Plain() =>
        new AsRecall(
            new AllStoredAndStagedEntities(stores, stagings)
        );

    /// <summary>The same, noting every type that is opened.</summary>
    private IRecall Observed(IProducerConsumerCollection<Type> opened) =>
        new TypeNotingRecall(
            Plain(),
            new EmptyWarps(),
            opened
        );

    /// <summary>Every version of every type the stores hold.</summary>
    private static async Task<IReadOnlyCollection<TypeVersion>> Versions(IStores stores) => await
        stores
            .Store<TypeVersion>()
            .All()
            .ToListAsync();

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
