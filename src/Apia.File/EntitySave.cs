namespace Apia.File;

/// <summary>The save of one entity: the directory and name it is kept under, its id, its fresh version and its bytes.</summary>
public sealed record EntitySave(string Directory, string Name, Guid Id, Guid Version, byte[] Body);
