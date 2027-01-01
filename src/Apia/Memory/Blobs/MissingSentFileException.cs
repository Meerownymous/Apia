namespace Apia.Memory.Blobs;

/// <summary>Reports that no sent file with this id is in the storage.</summary>
public sealed class MissingSentFileException(Guid id, Exception inner)
    : InvalidOperationException($"No file was sent with the id {id}, or it was removed a day after its URL expired.", inner);
