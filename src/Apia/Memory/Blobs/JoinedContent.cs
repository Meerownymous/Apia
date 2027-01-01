namespace Apia.Memory.Blobs;

/// <summary>Raw data made of pieces that follow each other.</summary>
public sealed class JoinedContent(IContents contents, IReadOnlyList<LocatedPiece> pieces)
    : ContentEnvelope(async () =>
        new ReopeningStream(
            await SizeOfWhole(contents, pieces[^1]),
            System.IO.Stream.Null,
            position => StreamFromPosition(contents, pieces, position)
        )
    )
{
    private static async Task<long> SizeOfWhole(IContents contents, LocatedPiece last)
    {
        await using var raw = await contents.RawData(last.Location);
        return last.From + raw.Length;
    }

    private static async Task<Stream> StreamFromPosition(IContents contents, IReadOnlyList<LocatedPiece> pieces, long position)
    {
        var located = pieces.Last(piece => piece.From <= position);
        var raw = await contents.RawData(located.Location);
        raw.Position = position - located.From;
        return raw;
    }
}
