namespace Apia.File;

/// <summary>Bytes of a stored entity, with its id and place.</summary>
public sealed record StoredEntity(Guid Id, StoredPlace Place, byte[] Body);
