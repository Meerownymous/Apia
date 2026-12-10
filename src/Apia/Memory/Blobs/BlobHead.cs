namespace Apia.Memory.Blobs;

/// <summary>A blob without its raw data: its id, its details, and the location its raw data lies under.</summary>
public sealed record BlobHead<T>(Guid Id, T Details, Guid Location);
