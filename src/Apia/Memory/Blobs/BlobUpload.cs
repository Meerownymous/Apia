namespace Apia.Memory.Blobs;

/// <summary>Upload of a blob's raw data in parts that isn't complete yet.</summary>
// Its id is the id of the blob.
public sealed record BlobUpload<TDetails>(Guid Id, Guid Location, long SizeBytes, int PartBytes, DateTime BegunAt);
