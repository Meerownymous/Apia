using Apia.Memory;

namespace Apia.Query;

/// <summary>
/// Lambda as AggregateQuery.
/// </summary>
public sealed class AsAggregateQuery<T>(Func<IRecall, IAsyncEnumerable<T>> inner) : IAggregateQuery<T>
{
    public IAsyncEnumerable<T> Results(IRecall recall) => inner(recall);
}
