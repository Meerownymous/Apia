using Apia.Memory;

namespace Apia.Query;

/// <summary>The given query, asked of what the given function makes of a recall, and printing as it does.</summary>
public sealed class RecallDecoratingAggregateQuery<T>(Func<IRecall, IRecall> decorated, IAggregateQuery<T> query)
    : AggregateQueryEnvelope<T>(recall =>
        query.Results(
            decorated(recall)
        )
    )
{
    public override string ToString() => $"{query}";
}
