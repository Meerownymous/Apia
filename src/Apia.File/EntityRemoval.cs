namespace Apia.File;

/// <summary>The removal of one entity: the directory and name of its type, and its id.</summary>
public sealed record EntityRemoval(string Directory, string Type, Guid Id);
