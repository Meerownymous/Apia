namespace Apia.File;

/// <summary>The removal of one entity from the directory and name it is kept under.</summary>
public sealed record EntityRemoval(string Directory, string Name, Guid Id);
