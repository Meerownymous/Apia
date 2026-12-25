using Apia.Identity;
using Apia.Query;

namespace Apia.Memory.Branch.Questions;

/// <summary>A query for one number that stands for the result of a query.</summary>
// Equal results give the same number, so a commit compares two numbers in place of the results.
public sealed class ProjectionFingerprintQuery<T>(IProjectionQuery<T> query, IIdentity<T> identity)
    : ProjectionQueryEnvelope<UInt128>(recall =>
        new AggregateFingerprintQuery<T>(
            new AsAggregateQuery<T>(_ => Single(query, recall)),
            identity
        ).Result(recall)
    )
{
    // A Stale commit prints the question whose answer changed, and we look for the query there.
    public override string ToString() => $"{query}";

    /// <summary>The result of the query, by itself.</summary>
    private static async IAsyncEnumerable<T> Single(IProjectionQuery<T> query, IRecall recall)
    {
        yield return await query.Result(recall);
    }
}
