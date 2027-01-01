namespace Apia.Memory.Blobs;

/// <summary>Answer for an id under which no file was sent, or whose file is removed already.</summary>
public readonly record struct NoSuchFile(Guid Id);
