using Apia.Memory;

namespace Apia.Query;

/// <summary>Aggregate query without values, answered by the query itself or by a warp for <see cref="NoTerms{TQuery}"/>.</summary>
public sealed class UntermedAggregateQuery<TQuery, T>(Func<IRecall, IAsyncEnumerable<T>> recallAsResults)
    : AggregateQueryEnvelope<T>(
        new TermedAggregateQuery<NoTerms<TQuery>, T>(
            new NoTerms<TQuery>(),
            (_, recall) => recallAsResults(recall)
        )
    );
