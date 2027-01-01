using Apia.Memory.Store;

namespace Apia.Memory.Blobs;

/// <summary>Bytes of a whole that are in none of the given ranges.</summary>
public sealed class UncoveredRanges(IReadOnlyCollection<RawDataRange> covered, long sizeBytes)
    : ReadOnlyCollectionEnvelope<RawDataRange>(() => Gaps(covered, sizeBytes))
{
    private static IReadOnlyCollection<RawDataRange> Gaps(IReadOnlyCollection<RawDataRange> covered, long sizeBytes)
    {
        var gaps = new List<RawDataRange>();
        var reachedBytes = 0L;
        foreach (
            var range in
                covered.OrderBy(range => range.From)
                    .Append(new RawDataRange(sizeBytes, 0))
        )
        {
            if (range.From > reachedBytes)
                gaps.Add(new RawDataRange(reachedBytes, range.From - reachedBytes));
            reachedBytes = Math.Max(reachedBytes, range.From + range.Bytes);
        }
        return gaps;
    }
}
