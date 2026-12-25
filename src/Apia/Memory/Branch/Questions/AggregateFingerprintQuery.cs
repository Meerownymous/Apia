using System.Buffers.Binary;
using Apia.Identity;
using Apia.Query;

namespace Apia.Memory.Branch.Questions;

/// <summary>One number for all results of a query, in any order.</summary>
// Equal results give the same number.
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

    /// <summary>Sum of the numbers of all results.</summary>
    private static async Task<UInt128> Sum(IIdentity<T> identity, IAsyncEnumerable<T> results) => await
        results.AggregateAsync(
            UInt128.Zero,
            (sum, result) => unchecked(sum + Fingerprint(identity, result))
        );

    /// <summary>Id of the result, as a number.</summary>
    private static UInt128 Fingerprint(IIdentity<T> identity, T result) =>
        BinaryPrimitives.ReadUInt128BigEndian(
            identity.Of(result)
                .ToByteArray()
        );
}
