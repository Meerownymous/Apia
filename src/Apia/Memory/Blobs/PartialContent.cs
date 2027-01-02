namespace Apia.Memory.Blobs;

/// <summary>One piece of raw data, from this byte on, with the size of the whole.</summary>
/// <remarks>Save every piece of a blob with the same details and the same size.</remarks>
public sealed class PartialContent(Stream raw, long from, long blobSizeBytes)
    : ContentEnvelope(
        () => throw new NotSupportedException(
            "A piece is only saved, because a stream around it would pass for the whole. Wrap the stream that you give "
            + "to PartialContent."
        ),
        async (contents, location) =>
        {
            await using (raw)
                await contents.WritePiece(location, raw, from, blobSizeBytes);
        }
    );
