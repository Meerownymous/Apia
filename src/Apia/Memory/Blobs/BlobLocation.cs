namespace Apia.Memory.Blobs;

/// <summary>The location of a blob's raw data, and a fingerprint of the details it was saved with.</summary>
public sealed record BlobLocation<TDetails>(Guid Id, Guid Location, Guid DetailsFingerprint);
