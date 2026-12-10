using System.Buffers.Binary;
using Apia.Query;

namespace Apia.Memory.Branch.Questions;

/// <summary>
/// A query for the fingerprint of the given query's results, the same in whatever order they come; it prints as the
/// given one does.
/// </summary>
public sealed class AggregateFingerprintQuery<T>(IAggregateQuery<T> query)
    : ProjectionQueryEnvelope<UInt128>(recall =>
        Sum(
            query.Results(recall)
        )
    )
{
    public override string ToString() => $"{query}";

    /// <summary>The sum of the results' fingerprints.</summary>
    private static async Task<UInt128> Sum(IAsyncEnumerable<T> results) => await
        results.AggregateAsync(
            UInt128.Zero,
            (sum, result) => unchecked(sum + Fingerprint(result))
        );

    /// <summary>The id of the values the result shows, as a number.</summary>
    private static UInt128 Fingerprint(T result) =>
        BinaryPrimitives.ReadUInt128BigEndian(
            new ShownValuesIdentity<T>()
                .Of(result)
                .ToByteArray()
        );
}
