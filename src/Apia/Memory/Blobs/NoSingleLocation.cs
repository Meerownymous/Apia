namespace Apia.Memory.Blobs;

/// <summary>Answer for a blob whose raw data lies in pieces, or is not all there yet.</summary>
public readonly record struct NoSingleLocation(Guid Id);
