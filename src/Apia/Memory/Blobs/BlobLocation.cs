namespace Apia.Memory.Blobs;

/// <summary>Location of a blob's raw data, with a fingerprint of the details saved with it.</summary>
public sealed record BlobLocation<TDetails>(Guid Id, Guid Location, Guid DetailsFingerprint);
