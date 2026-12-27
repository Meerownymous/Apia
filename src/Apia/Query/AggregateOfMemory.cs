using Apia.Memory;

namespace Apia.Query;

/// <summary>Results of an aggregate query, asked of a memory.</summary>
public sealed class AggregateOfMemory<T>(IMemory memory, IAggregateQuery<T> query) : IAsyncEnumerable<T>
{
    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default) =>
        memory.Recall()
            .Aggregate(query)
            .GetAsyncEnumerator(cancellationToken);
}
