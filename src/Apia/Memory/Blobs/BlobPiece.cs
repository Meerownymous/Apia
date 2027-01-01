namespace Apia.Memory.Blobs;

/// <summary>Stored piece of a blob's raw data, with the details and the size of the blob.</summary>
// Its raw data lies under its id.
public sealed record BlobPiece<TDetails>(
    Guid Id,
    Guid BlobId,
    TDetails Details,
    Guid DetailsFingerprint,
    long From,
    long LengthBytes,
    long BlobSizeBytes,
    DateTime ArrivedAt
);
