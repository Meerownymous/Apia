using Apia.Memory.Branch;

namespace Apia.Query;

/// <summary>Results that a branch gives for an aggregate query.</summary>
public sealed class AggregateOfBranch<T>(IBranch branch, IAggregateQuery<T> query) : IAsyncEnumerable<T>
{
    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default) =>
        branch.Recall()
            .Aggregate(query)
            .GetAsyncEnumerator(cancellationToken);
}
