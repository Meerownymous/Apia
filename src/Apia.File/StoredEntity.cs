namespace Apia.File;

/// <summary>The bytes of one stored entity, with its id and the version it is stored at.</summary>
public sealed record StoredEntity(Guid Id, Guid Version, byte[] Body);
