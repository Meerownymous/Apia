using System.Buffers.Binary;
using Apia.Identity;
using Apia.Query;

namespace Apia.Memory.Branch.Questions;

/// <summary>One number for all results of a query, regardless of their order.</summary>
// Equal results give the same number.
public sealed class AggregateFingerprintQuery<T>(IAggregateQuery<T> query, IIdentity<T> identity)
    : ProjectionQueryEnvelope<UInt128>(recall =>
        SumOfFingerprints(
            identity,
            query.Results(recall)
        )
    )
{
    public override string ToString() =>
        $"{query}";

    private static async Task<UInt128> SumOfFingerprints(IIdentity<T> identity, IAsyncEnumerable<T> results) => await
        results.AggregateAsync(
            UInt128.Zero,
            (sum, result) => unchecked(sum + IdAsNumber(identity, result))
        );

    private static UInt128 IdAsNumber(IIdentity<T> identity, T result) =>
        BinaryPrimitives.ReadUInt128BigEndian(
            identity.Of(result)
                .ToByteArray()
        );
}
