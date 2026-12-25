using Apia.Memory;

namespace Apia.Query;

/// <summary>An aggregate query that the given function answers, without a warp.</summary>
public sealed class AsAggregateQuery<T>(Func<IRecall, IAsyncEnumerable<T>> recallAsResults)
    : AggregateQueryEnvelope<T>(recallAsResults);
