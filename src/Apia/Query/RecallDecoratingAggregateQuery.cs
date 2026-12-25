using Apia.Memory;

namespace Apia.Query;

/// <summary>The given query, which reads from a recall that the function has decorated.</summary>
public sealed class RecallDecoratingAggregateQuery<T>(Func<IRecall, IRecall> recallAsDecoratedRecall, IAggregateQuery<T> inner)
    : AggregateQueryEnvelope<T>(recall =>
        inner.Results(
            recallAsDecoratedRecall(recall)
        )
    )
{
    public override string ToString() => $"{inner}";
}
