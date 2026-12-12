using Apia.Memory.Store;
using Apia.Memory;
using Apia.Query;

namespace Apia.Ram;

/// <summary>
/// The given query, answered twice within one turn of the given guard where the given kinds note its kind as new, and
/// throwing where the two answers differ; it prints as the given one does.
/// </summary>
/// <remarks>
/// The answers are compared as JSON in order. An answer that shows no values, such as a blob, passes. A query that
/// throws the first time throws as it does; one that throws the second time throws an InvalidOperationException naming
/// the query, unless it was cancelled. A kind whose verification failed is new again. Each ask of a kind that is not new
/// is the query's own.
/// </remarks>
public sealed class DeterminismVerifyingProjectionQuery<T>(IGuard guard, IQueryKinds kinds, IProjectionQuery<T> query)
    : ProjectionQueryEnvelope<T>(
        RecallAsVerifiedResult(guard, kinds, query)
    )
{
    public override string ToString() => $"{query}";

    /// <summary>The query's result, found as the one result of a query that is verified.</summary>
    private static Func<IRecall, Task<T>> RecallAsVerifiedResult(IGuard guard, IQueryKinds kinds, IProjectionQuery<T> query)
    {
        var verifying = new DeterminismVerifyingAggregateQuery<T>(
            guard,
            kinds,
            new SingleResultQuery(query)
        );
        return recall =>
            verifying.Results(recall)
                .SingleAsync()
                .AsTask();
    }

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
