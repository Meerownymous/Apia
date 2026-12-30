using Apia.Memory;

namespace Apia.Query;

/// <summary>Query that reads from a decorated recall.</summary>
public sealed class RecallDecoratingAggregateQuery<T>(Func<IRecall, IRecall> recallAsDecoratedRecall, IAggregateQuery<T> inner)
    : AggregateQueryEnvelope<T>(recall =>
        inner.Results(
            recallAsDecoratedRecall(recall)
        )
    )
{
    public override string ToString() => $"{inner}";
}
