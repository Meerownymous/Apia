namespace Apia.Memory.Store;

/// <summary>A stored entity and its version.</summary>
public readonly record struct Versioned<T>(T Entity, Guid Version);
