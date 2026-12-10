using Apia.Memory;

namespace Apia.Query;

/// <summary>
/// Lambda as AggregateQuery.
/// </summary>
public sealed class AsAggregateQuery<T>(Func<IRecall, IAsyncEnumerable<T>> inner) : AggregateQueryEnvelope<T>(inner);
