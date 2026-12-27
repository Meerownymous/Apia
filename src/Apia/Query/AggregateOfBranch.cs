using Apia.Memory;
using Apia.Memory.Branch;

namespace Apia.Query;

/// <summary>Results of an aggregate query, asked of a branch.</summary>
public sealed class AggregateOfBranch<T>(IBranch branch, IAggregateQuery<T> query) : IAsyncEnumerable<T>
{
    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default) =>
        branch.Recall()
            .Aggregate(query)
            .GetAsyncEnumerator(cancellationToken);
}
