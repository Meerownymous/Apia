namespace Apia.File;

/// <summary>An entity a commit removes: the directory and name of its type, and its id.</summary>
public sealed record RemovedEntity(string Directory, string Type, Guid Id);
