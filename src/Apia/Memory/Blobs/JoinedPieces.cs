using Apia.Memory.Store;

namespace Apia.Memory.Blobs;

/// <summary>Pieces that together are the whole raw data, or no pieces while a byte is missing.</summary>
// Of two pieces with the same byte, the later one counts.
public sealed class JoinedPieces<TDetails>(IReadOnlyCollection<BlobPiece<TDetails>> arrived)
    : ReadOnlyCollectionEnvelope<LocatedPiece>(() =>
        arrived.Count > 0 && arrived.Sum(piece => piece.Bytes) >= arrived.First().SizeBytes
            ? PiecesUnlessBroken(arrived)
            : []
    )
{
    private static IReadOnlyCollection<LocatedPiece> PiecesUnlessBroken(IReadOnlyCollection<BlobPiece<TDetails>> arrived)
    {
        var joined = new List<LocatedPiece>();
        var sizeBytes = arrived.First().SizeBytes;
        var reachedBytes = 0L;
        var isBroken = false;
        do
        {
            var next = arrived.Where(piece => piece.From <= reachedBytes && Reaches(piece, reachedBytes))
                .OrderByDescending(piece => piece.ArrivedAt)
                .Take(1)
                .ToList();
            joined.AddRange(
                next.Select(piece => new LocatedPiece(piece.Id, piece.From))
            );
            reachedBytes = next.Sum(piece => piece.From + piece.Bytes);
            isBroken = next.Count == 0;
        } while (!isBroken && reachedBytes < sizeBytes);
        return isBroken ? [] : joined;
    }

    private static bool Reaches(BlobPiece<TDetails> piece, long position) =>
        piece.From + piece.Bytes > position || piece.SizeBytes == 0;
}
