using Apia.Memory;

namespace Apia.Query;

/// <summary>A projection query that answers as the given function does.</summary>
public sealed class AsProjectionQuery<T>(Func<IRecall, Task<T>> inner) : ProjectionQueryEnvelope<T>(inner);
