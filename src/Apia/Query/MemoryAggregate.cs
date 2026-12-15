using Apia.Memory;

namespace Apia.Query;

/// <summary>The results of an aggregate query, as the given memory gives them.</summary>
public sealed class MemoryAggregate<T>(IMemory memory, IAggregateQuery<T> query) : IAsyncEnumerable<T>
{
    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default) =>
        memory.Recall()
            .Aggregate(query)
            .GetAsyncEnumerator(cancellationToken);
}
