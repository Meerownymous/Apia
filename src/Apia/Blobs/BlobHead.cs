namespace Apia.Blobs;

/// <summary>A blob as a store keeps it, without its raw data: its id, its details, and where its raw data lies in the memory's contents.</summary>
public sealed record BlobHead<T>(Guid Id, T Details, Guid Location);
