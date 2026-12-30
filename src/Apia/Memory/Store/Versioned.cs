namespace Apia.Memory.Store;

/// <summary>Stored entity with its version.</summary>
public readonly record struct Versioned<T>(T Entity, Guid Version);
