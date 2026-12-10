namespace Apia.File;

/// <summary>The save of one entity: the directory and name of its type, its id, its fresh version and its bytes.</summary>
public sealed record EntitySave(string Directory, string Type, Guid Id, Guid Version, byte[] Body);
