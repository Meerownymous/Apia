namespace Apia.Memory.Store;

/// <summary>A stored entity and the version it is stored at.</summary>
public readonly record struct Versioned<T>(T Entity, Guid Version);
