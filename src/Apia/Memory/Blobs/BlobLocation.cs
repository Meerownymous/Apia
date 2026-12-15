namespace Apia.Memory.Blobs;

/// <summary>
/// Where the raw data of the blob with the given id lies, and the fingerprint of the details it was saved with.
/// </summary>
public sealed record BlobLocation<TDetails>(Guid Id, Guid Location, Guid DetailsFingerprint);
