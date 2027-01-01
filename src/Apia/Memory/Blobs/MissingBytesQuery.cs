using Apia.Identity;
using Apia.Query;
using Replycate;

namespace Apia.Memory.Blobs;

/// <summary>Bytes that a blob with these details and this size lacks.</summary>
/// <remarks>Pass the details and the size that each piece is saved with.</remarks>
// It reads the pieces first, because they are gone once the blob is whole, and every byte would count as missing. If all
// bytes are there and nobody joined them, for example after a crash or because another blob came first, it names the last
// piece, because saving that one joins them.
public sealed class MissingBytesQuery<TDetails>(Guid id, TDetails details, long blobSizeBytes)
    : ProjectionQueryEnvelope<IReadOnlyCollection<RawDataRange>>(async recall =>
        {
            var fingerprint = new JsonIdentity<TDetails>()
                .Of(details);
            var pieces = await recall.Entities<BlobPiece<TDetails>>()
                .Matching(piece =>
                    piece.BlobId == id && piece.DetailsFingerprint == fingerprint && piece.BlobSizeBytes == blobSizeBytes
                ).OrderByDescending(piece => piece.ArrivedAt)
                .ToListAsync();
            var location = await recall.Entities<BlobLocation<TDetails>>()
                .Entity(id);
            var found = await recall.Blobs<TDetails>()
                .EntityOr(
                    id,
                    new NoSuch<Guid>(id),
                    new Incomplete<Guid>(id)
                );
            var isWhole = location is { Value: BlobLocation<TDetails> stored }
                && stored.DetailsFingerprint == fingerprint
                && found is { Value: IBlob<TDetails> blob }
                && await LengthBytes(blob) == blobSizeBytes;
            return isWhole
                ? []
                : MissingRanges(found is { Value: NoSuch<Guid> } ? [] : pieces, blobSizeBytes);
        }
    )
{
    public override string ToString() =>
        $"MissingBytesQuery {{ Entity = {typeof(TDetails)}, Id = {id}, BlobSizeBytes = {blobSizeBytes} }}";

    private static async Task<long> LengthBytes(IBlob<TDetails> blob)
    {
        await using var raw = await blob.RawData();
        return raw.Length;
    }

    private static IReadOnlyCollection<RawDataRange> MissingRanges(IReadOnlyCollection<BlobPiece<TDetails>> newestFirst, long blobSizeBytes)
    {
        var arrived = newestFirst.Select(piece => new RawDataRange(piece.From, piece.LengthBytes))
            .Where(range => range.LengthBytes > 0)
            .ToList();
        var gaps = new UncoveredRanges(arrived, blobSizeBytes);
        return gaps.Count > 0
            ? gaps
            : arrived.Append(new RawDataRange(0, blobSizeBytes))
                .Take(1)
                .ToList();
    }
}
