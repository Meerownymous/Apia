namespace Apia.Memory.Blobs;

/// <summary>Piece of a blob's raw data that waits for the other pieces.</summary>
// Its raw data lies under its id.
public sealed record BlobPiece<TDetails>(
    Guid Id,
    Guid BlobId,
    TDetails Details,
    Guid DetailsFingerprint,
    long From,
    long Bytes,
    long SizeBytes,
    DateTime ArrivedAt
);
