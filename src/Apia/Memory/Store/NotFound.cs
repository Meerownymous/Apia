namespace Apia.Memory.Store;

/// <summary>Answer for an id without an entity.</summary>
public readonly record struct NotFound(Guid Id);
