namespace Apia.File;

/// <summary>A saved entity as bytes, with a new version and the directory and name that its files have.</summary>
public sealed record EntitySave(string Directory, string Name, Guid Id, Guid Version, byte[] Body);
