using Apia.Identity;
using Apia.Query;

namespace Apia.Memory.Branch.Questions;

/// <summary>One number for the result of a query.</summary>
// Equal results give the same number.
public sealed class ProjectionFingerprintQuery<T>(IProjectionQuery<T> query, IIdentity<T> identity)
    : ProjectionQueryEnvelope<UInt128>(recall =>
        new AggregateFingerprintQuery<T>(
            new AsAggregateQuery<T>(_ => SingleResult(query, recall)),
            identity
        ).Result(recall)
    )
{
    public override string ToString() =>
        // A Stale commit prints the question whose answer changed, and we look for the query there.
        $"{query}";

    private static async IAsyncEnumerable<T> SingleResult(IProjectionQuery<T> query, IRecall recall)
    {
        yield return await query.Result(recall);
    }
}
