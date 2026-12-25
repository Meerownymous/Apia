namespace Apia.File;

/// <summary>Removal of an entity from its files.</summary>
public sealed record EntityRemoval(string Directory, string Name, Guid Id);
