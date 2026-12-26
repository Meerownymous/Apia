using System.Collections.Concurrent;
using System.Linq.Expressions;
using Apia.Memory.Branch.Revisions;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch.Questions;

/// <summary>Recall that notes each query as a question.</summary>
// A stream of entities counts as a query too.
public sealed class QuestionNotingRecall(
    IAllEntities all,
    IStores stores,
    IStagings staged,
    IShownValues shownValues,
    Action<IProjectionQuery<bool>, IStagings, IReadOnlyDictionary<Type, bool>> note
)
    : IRecall
{
    public async IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query)
    {
        var snapshot = staged.Snapshot();
        var readRevisions = NoRevisions();
        var results = await query
            .Results(
                Recall(snapshot, readRevisions)
            ).ToListAsync();
        var identity = new ShownValuesIdentity<T>(shownValues);
        await Note(
            new AggregateFingerprintQuery<T>(query, identity),
            new AggregateFingerprintQuery<T>(
                new AsAggregateQuery<T>(_ => results.ToAsyncEnumerable()),
                identity
            ),
            snapshot,
            readRevisions
        );
        foreach (var result in results)
            yield return result;
    }

    public async Task<T> Projection<T>(IProjectionQuery<T> query)
    {
        var snapshot = staged.Snapshot();
        var readRevisions = NoRevisions();
        var result = await query.Result(
            Recall(snapshot, readRevisions)
        );
        var identity = new ShownValuesIdentity<T>(shownValues);
        await Note(
            new ProjectionFingerprintQuery<T>(query, identity),
            new ProjectionFingerprintQuery<T>(
                new AsProjectionQuery<T>(_ => Task.FromResult(result)),
                identity
            ),
            snapshot,
            readRevisions
        );
        return result;
    }

    public IEntities<T> Entities<T>() =>
        new ConditionResolvingEntities<T>(
            new QuestionAskingEntities<T>(
                this,
                all.Entities<T>()
            )
        );

    /// <summary>Notes a query with its answer.</summary>
    private async Task Note(
        IProjectionQuery<UInt128> query,
        IProjectionQuery<UInt128> answeredQuery,
        IStagings snapshot,
        ConcurrentDictionary<Type, bool> readRevisions
    ) =>
        note(
            new IsAnswerSameQuery<UInt128>(
                query,
                await answeredQuery.Result(
                    Recall(snapshot, readRevisions)
                )
            ),
            snapshot,
            readRevisions
        );

    /// <summary>Read revisions, none yet.</summary>
    // Only the keys count. A query reads few revisions, so there is room for two at first.
    private static ConcurrentDictionary<Type, bool> NoRevisions() => new(1, 2);

    /// <summary>Recall of the stores with staged changes applied, which notes the revisions read.</summary>
    private IRecall Recall(IStagings snapshot, ConcurrentDictionary<Type, bool> readRevisions) =>
        new AsRecall(
            new AllStoredStagedEntities(
                new ReadRevisionNotingStores(stores, revision => readRevisions.TryAdd(revision, true)),
                snapshot
            )
        );

    /// <summary>Entities whose streams count as queries.</summary>
    private sealed class QuestionAskingEntities<T>(IRecall recall, IEntities<T> inner)
        : EntitiesEnvelope<T>(
            inner.Entity,
            () => recall.Aggregate(new AllEntitiesQuery<T>()),
            conditions =>
                recall.Aggregate(new MatchingEntitiesQuery<T>(conditions))
        );
}
