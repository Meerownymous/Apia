using Apia.Memory.Store;
using Apia.Memory;
using Apia.Query;

namespace Apia.Ram;

/// <summary>
/// The given query, answered twice within one turn of the given guard the first time it is asked, and throwing where
/// the two answers differ; it prints as the given one does.
/// </summary>
/// <remarks>
/// The answers are compared as JSON in order. An answer that shows no values, such as a blob, passes. A query that
/// throws the first time throws as it does; one that throws the second time throws an InvalidOperationException naming
/// the query, unless it was cancelled. Each ask after the first is the query's own.
/// </remarks>
public sealed class DeterminismVerifyingProjectionQuery<T>(IGuard guard, IProjectionQuery<T> query)
    : ProjectionQueryEnvelope<T>(
        RecallAsVerifiedResult(guard, query)
    )
{
    public override string ToString() => $"{query}";

    /// <summary>The query's result, found as the one result of a query that is verified.</summary>
    private static Func<IRecall, Task<T>> RecallAsVerifiedResult(IGuard guard, IProjectionQuery<T> query) =>
        RecallAsOnlyResult(
            new DeterminismVerifyingAggregateQuery<T>(
                guard,
                new SingleResultQuery(query)
            )
        );

    /// <summary>The only result of the query.</summary>
    private static Func<IRecall, Task<T>> RecallAsOnlyResult(IAggregateQuery<T> query) =>
        recall =>
            query.Results(recall)
                .SingleAsync()
                .AsTask();

    /// <summary>The result of the given query as the one result of an aggregate query; it prints as the given one does.</summary>
    private sealed class SingleResultQuery(IProjectionQuery<T> query)
        : AggregateQueryEnvelope<T>(recall => SingleResult(query, recall))
    {
        public override string ToString() => $"{query}";

        private static async IAsyncEnumerable<T> SingleResult(IProjectionQuery<T> query, IRecall recall)
        {
            yield return await query.Result(recall);
        }
    }
}
