namespace Apia.File;

/// <summary>Saved entity as bytes, with a new version.</summary>
public sealed record EntitySave(string Directory, string Name, Guid Id, Guid Version, byte[] Body);
