using Apia.Memory;

namespace Apia.Query;

/// <summary>The given query, asked of a decorated recall, and printing as the query does.</summary>
public sealed class RecallDecoratingAggregateQuery<T>(Func<IRecall, IRecall> recallAsDecoratedRecall, IAggregateQuery<T> inner)
    : AggregateQueryEnvelope<T>(recall =>
        inner.Results(
            recallAsDecoratedRecall(recall)
        )
    )
{
    public override string ToString() => $"{inner}";
}
