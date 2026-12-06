namespace Apia.File;

/// <summary>An entity a commit saves: the directory and name of its type, its id, its fresh version and its bytes.</summary>
public sealed record SavedEntity(string Directory, string Type, Guid Id, Guid Version, byte[] Body);
