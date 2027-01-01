using Apia.Memory.Store;

namespace Apia.Memory.Blobs;

/// <summary>Pieces that together are the whole raw data, or no pieces while a byte is missing.</summary>
// If a piece came twice, the later one counts. Other pieces that overlap have the same bytes there.
public sealed class JoinedPieces<TDetails>(IReadOnlyCollection<BlobPiece<TDetails>> arrivedPieces)
    : ReadOnlyCollectionEnvelope<LocatedPiece>(() =>
        arrivedPieces.Count > 0 && arrivedPieces.Sum(piece => piece.LengthBytes) >= arrivedPieces.First().BlobSizeBytes
            ? PiecesUnlessBroken(arrivedPieces)
            : []
    )
{
    private static IReadOnlyCollection<LocatedPiece> PiecesUnlessBroken(IReadOnlyCollection<BlobPiece<TDetails>> arrivedPieces)
    {
        var joined = new List<LocatedPiece>();
        var blobSizeBytes = arrivedPieces.First().BlobSizeBytes;
        var reachedBytes = 0L;
        var isBroken = false;
        do
        {
            var next = arrivedPieces.Where(piece => piece.From <= reachedBytes && Reaches(piece, reachedBytes))
                .OrderByDescending(piece => piece.ArrivedAt)
                .Take(1)
                .ToList();
            joined.AddRange(
                next.Select(piece => new LocatedPiece(piece.Id, piece.From))
            );
            reachedBytes = next.Sum(piece => piece.From + piece.LengthBytes);
            isBroken = next.Count == 0;
        } while (!isBroken && reachedBytes < blobSizeBytes);
        return isBroken ? [] : joined;
    }

    private static bool Reaches(BlobPiece<TDetails> piece, long position) =>
        piece.From + piece.LengthBytes > position || piece.BlobSizeBytes == 0;
}
