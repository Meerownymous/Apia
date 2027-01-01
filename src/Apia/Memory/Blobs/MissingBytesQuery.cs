using Apia.Identity;
using Apia.Memory.Store;
using Apia.Query;

namespace Apia.Memory.Blobs;

/// <summary>Bytes that a blob with these details and this size lacks.</summary>
/// <remarks>Pass the details and the size that each piece is saved with.</remarks>
// It reads the pieces before the location, so a blob that becomes whole in between has no missing bytes. If all bytes are
// there and nobody joined them, for example after a crash, it names the last piece, because saving that one joins them.
public sealed class MissingBytesQuery<TDetails>(Guid id, TDetails details, long sizeBytes)
    : ProjectionQueryEnvelope<IReadOnlyCollection<RawDataRange>>(async recall =>
        {
            var fingerprint = new JsonIdentity<TDetails>()
                .Of(details);
            var pieces = await recall.Entities<BlobPiece<TDetails>>()
                .Matching(piece =>
                    piece.BlobId == id && piece.DetailsFingerprint == fingerprint && piece.SizeBytes == sizeBytes
                ).OrderByDescending(piece => piece.ArrivedAt)
                .ToListAsync();
            var location = await recall.Entities<BlobLocation<TDetails>>()
                .Entity(id);
            var found = await recall.Blobs<TDetails>()
                .EntityOr(
                    id,
                    new NotFound(id),
                    new IncompleteBlob(id)
                );
            var isWhole = location is { Value: BlobLocation<TDetails> stored }
                && stored.DetailsFingerprint == fingerprint
                && found is { Value: IBlob<TDetails> blob }
                && await LengthBytes(blob) == sizeBytes;
            return isWhole
                ? []
                : MissingRanges(found is { Value: NotFound } ? [] : pieces, sizeBytes);
        }
    )
{
    public override string ToString() =>
        $"MissingBytesQuery {{ Entity = {typeof(TDetails)}, Id = {id}, SizeBytes = {sizeBytes} }}";

    private static async Task<long> LengthBytes(IBlob<TDetails> blob)
    {
        await using var raw = await blob.RawData();
        return raw.Length;
    }

    private static IReadOnlyCollection<RawDataRange> MissingRanges(IReadOnlyCollection<BlobPiece<TDetails>> newestFirst, long sizeBytes)
    {
        var arrived = newestFirst.Select(piece => new RawDataRange(piece.From, piece.Bytes))
            .Where(range => range.Bytes > 0)
            .ToList();
        var gaps = new UncoveredRanges(arrived, sizeBytes);
        return gaps.Count > 0
            ? gaps
            : arrived.Append(new RawDataRange(0, sizeBytes))
                .Take(1)
                .ToList();
    }
}
