namespace Apia.File;

/// <summary>The save of one entity at a fresh version, under the directory and name it is kept in.</summary>
public sealed record EntitySave(string Directory, string Name, Guid Id, Guid Version, byte[] Body);
