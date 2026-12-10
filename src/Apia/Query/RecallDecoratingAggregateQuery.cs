using Apia.Memory;

namespace Apia.Query;

/// <summary>The given query, asked of what the given function makes of a recall, and printing as it does.</summary>
public sealed class RecallDecoratingAggregateQuery<T>(Func<IRecall, IRecall> recallAsDecoratedRecall, IAggregateQuery<T> inner)
    : AggregateQueryEnvelope<T>(recall =>
        inner.Results(
            recallAsDecoratedRecall(recall)
        )
    )
{
    public override string ToString() => $"{inner}";
}
