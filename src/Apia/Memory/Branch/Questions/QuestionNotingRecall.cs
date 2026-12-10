using System.Linq.Expressions;
using Apia.Memory.Entities;
using Apia.Memory.Store;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Branch.Questions;

/// <summary>
/// The given recall, which answers every query and every stream of entities over the given stores with what is staged
/// over them, and notes whether the answer is still the same as a question, with what was staged then.
/// </summary>
public sealed class QuestionNotingRecall(
    IRecall inner,
    IStores stores,
    IStagings staged,
    Action<IProjectionQuery<bool>, IStagings> note
)
    : IRecall
{
    public async IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query)
    {
        var beside = staged.Snapshot();
        var results = await query
            .Results(
                Recall(beside)
            )
            .ToListAsync();
        await Note(
            new AggregateFingerprintQuery<T>(query),
            new AggregateFingerprintQuery<T>(
                new AsAggregateQuery<T>(_ => results.ToAsyncEnumerable())
            ),
            beside
        );
        foreach (var result in results)
            yield return result;
    }

    public async Task<T> Projection<T>(IProjectionQuery<T> query)
    {
        var beside = staged.Snapshot();
        var result = await query.Result(
            Recall(beside)
        );
        await Note(
            new ProjectionFingerprintQuery<T>(query),
            new ProjectionFingerprintQuery<T>(
                new AsProjectionQuery<T>(_ => Task.FromResult(result))
            ),
            beside
        );
        return result;
    }

    public IEntities<T> Entities<T>() =>
        new ConditionResolvingEntities<T>(
            new ConditionVerifyingEntities<T>(
                new QuestionAskingEntities<T>(
                    this,
                    inner.Entities<T>()
                )
            )
        );

    /// <summary>Notes the question whether the query answers as the answered one does.</summary>
    private async Task Note(IProjectionQuery<UInt128> query, IProjectionQuery<UInt128> answered, IStagings beside) =>
        note(
            new SameAnswerQuery<UInt128>(
                query,
                await answered.Result(inner)
            ),
            beside
        );

    /// <summary>The stores with these stagings over them.</summary>
    private IRecall Recall(IStagings beside) =>
        new AsRecall(
            new AllStoredAndStagedEntities(stores, beside)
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
