namespace Apia.Memory.Blobs;

/// <summary>Locations of a blob's raw data, with a fingerprint of the details saved with it.</summary>
public sealed record BlobLocation<TDetails>(Guid Id, LocatedPiece[] Pieces, Guid DetailsFingerprint);
