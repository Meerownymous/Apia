namespace Apia.Memory.Blobs;

/// <summary>Locations of a blob's raw data, with a fingerprint of the details saved with it.</summary>
// Complete is empty until the raw data is complete, and Awaited is empty unless an upload is open.
public sealed record BlobLocation<TDetails>(Guid Id, Guid[] Complete, Guid[] Awaited, Guid DetailsFingerprint);
