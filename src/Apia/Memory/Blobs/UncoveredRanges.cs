using Apia.Memory.Store;

namespace Apia.Memory.Blobs;

/// <summary>Bytes of a whole that are in none of the given ranges.</summary>
public sealed class UncoveredRanges(IReadOnlyCollection<RawDataRange> coveredRanges, long sizeBytes)
    : ReadOnlyCollectionEnvelope<RawDataRange>(() => Gaps(coveredRanges, sizeBytes))
{
    private static IReadOnlyCollection<RawDataRange> Gaps(IReadOnlyCollection<RawDataRange> coveredRanges, long sizeBytes)
    {
        var gaps = new List<RawDataRange>();
        var reachedBytes = 0L;
        foreach (
            var range in
                coveredRanges.OrderBy(range => range.From)
                    .Append(new RawDataRange(sizeBytes, 0))
        )
        {
            if (range.From > reachedBytes)
                gaps.Add(new RawDataRange(reachedBytes, range.From - reachedBytes));
            reachedBytes = Math.Max(reachedBytes, range.From + range.LengthBytes);
        }
        return gaps;
    }
}
