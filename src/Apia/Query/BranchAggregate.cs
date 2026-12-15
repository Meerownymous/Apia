using Apia.Memory;
using Apia.Memory.Branch;

namespace Apia.Query;

/// <summary>The results of an aggregate query, as the given branch gives them.</summary>
public sealed class BranchAggregate<T>(IBranch branch, IAggregateQuery<T> query) : IAsyncEnumerable<T>
{
    public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default) =>
        branch.Recall()
            .Aggregate(query)
            .GetAsyncEnumerator(cancellationToken);
}
