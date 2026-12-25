using Apia.Memory;

namespace Apia.Query;

/// <summary>Projection query made of a function, without a warp.</summary>
public sealed class AsProjectionQuery<T>(Func<IRecall, Task<T>> recallAsResult)
    : ProjectionQueryEnvelope<T>(recallAsResult);
