namespace Apia.Blobs;

/// <summary>A blob as a store keeps it: its id, its details, and where its raw data lies in the memory's contents.</summary>
public sealed record StoredBlob<T>(Guid Id, T Details, Guid Content);
