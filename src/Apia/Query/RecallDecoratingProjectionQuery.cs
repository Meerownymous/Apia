using Apia.Memory;

namespace Apia.Query;

/// <summary>Query asked of a decorated recall.</summary>
public sealed class RecallDecoratingProjectionQuery<T>(Func<IRecall, IRecall> recallAsDecoratedRecall, IProjectionQuery<T> inner)
    : ProjectionQueryEnvelope<T>(recall =>
        inner.Result(
            recallAsDecoratedRecall(recall)
        )
    )
{
    public override string ToString() => $"{inner}";
}
