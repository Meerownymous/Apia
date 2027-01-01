namespace Apia.Memory.Blobs;

/// <summary>Answer for a blob whose raw data lies in pieces.</summary>
public readonly record struct NoSingleLocation(Guid Id);
