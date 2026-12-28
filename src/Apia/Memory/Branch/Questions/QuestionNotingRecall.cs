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
                RecallWithNotedRevisions(snapshot, readRevisions)
            ).ToListAsync();
        var identity = new ShownValuesIdentity<T>(shownValues);
        await NoteWithAnswer(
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
            RecallWithNotedRevisions(snapshot, readRevisions)
        );
        var identity = new ShownValuesIdentity<T>(shownValues);
        await NoteWithAnswer(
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

    private async Task NoteWithAnswer(
        IProjectionQuery<UInt128> query,
        IProjectionQuery<UInt128> answeredQuery,
        IStagings snapshot,
        ConcurrentDictionary<Type, bool> readRevisions
    ) =>
        note(
            new IsAnswerSameQuery<UInt128>(
                query,
                await answeredQuery.Result(
                    RecallWithNotedRevisions(snapshot, readRevisions)
                )
            ),
            snapshot,
            readRevisions
        );

    private static ConcurrentDictionary<Type, bool> NoRevisions() =>
        // Only the keys count. A query reads few revisions, so there is room for two at first.
        new(1, 2);

    private IRecall RecallWithNotedRevisions(IStagings snapshot, ConcurrentDictionary<Type, bool> readRevisions) =>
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
