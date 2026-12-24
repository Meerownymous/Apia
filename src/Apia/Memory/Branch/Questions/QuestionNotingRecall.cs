using System.Linq.Expressions;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch.Questions;

/// <summary>The recall of the given entities, which notes every query and every stream of entities it answers as a question.</summary>
public sealed class QuestionNotingRecall(
    IAllEntities all,
    IStores stores,
    IStagings staged,
    IShownValues shownValues,
    Action<IProjectionQuery<bool>, IStagings> note
)
    : IRecall
{
    public async IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query)
    {
        var snapshot = staged.Snapshot();
        var results = await query
            .Results(
                Recall(snapshot)
            ).ToListAsync();
        var identity = new ShownValuesIdentity<T>(shownValues);
        await Note(
            new AggregateFingerprintQuery<T>(query, identity),
            new AggregateFingerprintQuery<T>(
                new AsAggregateQuery<T>(_ => results.ToAsyncEnumerable()),
                identity
            ),
            snapshot
        );
        foreach (var result in results)
            yield return result;
    }

    public async Task<T> Projection<T>(IProjectionQuery<T> query)
    {
        var snapshot = staged.Snapshot();
        var result = await query.Result(
            Recall(snapshot)
        );
        var identity = new ShownValuesIdentity<T>(shownValues);
        await Note(
            new ProjectionFingerprintQuery<T>(query, identity),
            new ProjectionFingerprintQuery<T>(
                new AsProjectionQuery<T>(_ => Task.FromResult(result)),
                identity
            ),
            snapshot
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

    /// <summary>Notes the question whether the query answers as the answered one does.</summary>
    private async Task Note(IProjectionQuery<UInt128> query, IProjectionQuery<UInt128> answeredQuery, IStagings snapshot) =>
        note(
            new SameAnswerQuery<UInt128>(
                query,
                await answeredQuery.Result(
                    Recall(snapshot)
                )
            ),
            snapshot
        );

    /// <summary>The stores with these stagings over them.</summary>
    private IRecall Recall(IStagings snapshot) =>
        new AsRecall(
            new AllStoredStagedEntities(stores, snapshot)
        );

    /// <summary>The given entities, streamed as queries of the recall.</summary>
    private sealed class QuestionAskingEntities<T>(IRecall recall, IEntities<T> inner)
        : EntitiesEnvelope<T>(
            inner.Entity,
            () => recall.Aggregate(new AllEntitiesQuery<T>()),
            conditions =>
                recall.Aggregate(
                    new MatchingEntitiesQuery<T>(conditions)
                )
        );
}
