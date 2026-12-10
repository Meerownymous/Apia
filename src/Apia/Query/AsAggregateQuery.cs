using Apia.Memory;

namespace Apia.Query;

/// <summary>An aggregate query that answers as the given function does.</summary>
public sealed class AsAggregateQuery<T>(Func<IRecall, IAsyncEnumerable<T>> inner) : AggregateQueryEnvelope<T>(inner);
