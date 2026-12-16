using Apia.Memory;

namespace Apia.Query;

/// <summary>A projection query that answers as the given function does; no warp answers it.</summary>
public sealed class AsProjectionQuery<T>(Func<IRecall, Task<T>> recallAsResult)
    : ProjectionQueryEnvelope<T>(recallAsResult);
