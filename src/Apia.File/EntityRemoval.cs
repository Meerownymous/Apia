namespace Apia.File;

/// <summary>The removal of one entity: the directory and name it is kept under, and its id.</summary>
public sealed record EntityRemoval(string Directory, string Name, Guid Id);
