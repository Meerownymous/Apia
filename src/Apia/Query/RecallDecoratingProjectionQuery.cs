using Apia.Memory;

namespace Apia.Query;

/// <summary>The given query, which reads from a recall that the function has decorated.</summary>
public sealed class RecallDecoratingProjectionQuery<T>(Func<IRecall, IRecall> recallAsDecoratedRecall, IProjectionQuery<T> inner)
    : ProjectionQueryEnvelope<T>(recall =>
        inner.Result(
            recallAsDecoratedRecall(recall)
        )
    )
{
    public override string ToString() => $"{inner}";
}
