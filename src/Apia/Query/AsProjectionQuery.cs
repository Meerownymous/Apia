using Apia.Memory;

namespace Apia.Query;

/// <summary>A projection query that the given function answers, without a warp.</summary>
public sealed class AsProjectionQuery<T>(Func<IRecall, Task<T>> recallAsResult)
    : ProjectionQueryEnvelope<T>(recallAsResult);
