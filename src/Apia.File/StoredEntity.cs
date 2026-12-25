namespace Apia.File;

/// <summary>The bytes of one stored entity, with its id and its place.</summary>
public sealed record StoredEntity(Guid Id, StoredPlace Place, byte[] Body);
