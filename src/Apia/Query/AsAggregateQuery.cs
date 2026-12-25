using Apia.Memory;

namespace Apia.Query;

/// <summary>Aggregate query made of a function, without a warp.</summary>
public sealed class AsAggregateQuery<T>(Func<IRecall, IAsyncEnumerable<T>> recallAsResults)
    : AggregateQueryEnvelope<T>(recallAsResults);
