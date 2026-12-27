using Apia.Memory;

namespace Apia.Query;

/// <summary>Results of an aggregate query, asked of a recall.</summary>
public sealed class AggregateOfRecall<T>(Func<IRecall> recall, IAggregateQuery<T> query) : IAsyncEnumerable<T>
{
    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default) =>
        recall()
            .Aggregate(query)
            .GetAsyncEnumerator(cancellationToken);
}
