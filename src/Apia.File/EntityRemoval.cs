namespace Apia.File;

/// <summary>The removal of an entity, with the directory and the name that its files have.</summary>
public sealed record EntityRemoval(string Directory, string Name, Guid Id);
