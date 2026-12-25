using System.Buffers.Binary;
using Apia.Identity;
using Apia.Query;

namespace Apia.Memory.Branch.Questions;

/// <summary>A query for one number that stands for all results of a query, in any order.</summary>
// Equal results give the same number, so a commit compares two numbers in place of all results.
public sealed class AggregateFingerprintQuery<T>(IAggregateQuery<T> query, IIdentity<T> identity)
    : ProjectionQueryEnvelope<UInt128>(recall =>
        Sum(
            identity,
            query.Results(recall)
        )
    )
{
    // A Stale commit prints the question whose answer changed, and we look for the query there.
    public override string ToString() => $"{query}";

    /// <summary>The sum of the numbers of all results, which is the same in any order.</summary>
    private static async Task<UInt128> Sum(IIdentity<T> identity, IAsyncEnumerable<T> results) => await
        results.AggregateAsync(
            UInt128.Zero,
            (sum, result) => unchecked(sum + Fingerprint(identity, result))
        );

    /// <summary>The id of the result, as a number.</summary>
    private static UInt128 Fingerprint(IIdentity<T> identity, T result) =>
        BinaryPrimitives.ReadUInt128BigEndian(
            identity.Of(result)
                .ToByteArray()
        );
}
