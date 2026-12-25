namespace Apia.Memory.Store;

/// <summary>Stored entity and its version.</summary>
public readonly record struct Versioned<T>(T Entity, Guid Version);
