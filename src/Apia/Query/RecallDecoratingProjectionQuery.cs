using Apia.Memory;

namespace Apia.Query;

/// <summary>The given query, asked of a decorated recall, and printing as the query does.</summary>
public sealed class RecallDecoratingProjectionQuery<T>(Func<IRecall, IRecall> recallAsDecoratedRecall, IProjectionQuery<T> inner)
    : ProjectionQueryEnvelope<T>(recall =>
        inner.Result(
            recallAsDecoratedRecall(recall)
        )
    )
{
    public override string ToString() => $"{inner}";
}
