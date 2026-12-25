using Apia.Identity;
using Apia.Query;

namespace Apia.Memory.Branch.Questions;

/// <summary>A query for the fingerprint of the given query's result; it prints as that query does.</summary>
public sealed class ProjectionFingerprintQuery<T>(IProjectionQuery<T> query, IIdentity<T> identity)
    : ProjectionQueryEnvelope<UInt128>(recall =>
        new AggregateFingerprintQuery<T>(
            new AsAggregateQuery<T>(_ => Single(query, recall)),
            identity
        ).Result(recall)
    )
{
    public override string ToString() => $"{query}";

    /// <summary>The result of the query, by itself.</summary>
    private static async IAsyncEnumerable<T> Single(IProjectionQuery<T> query, IRecall recall)
    {
        yield return await query.Result(recall);
    }
}
