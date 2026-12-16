namespace Apia.File;

/// <summary>The bytes of one stored entity, with its id and the place they lie at.</summary>
public sealed record StoredEntity(Guid Id, StoredPlace Place, byte[] Body);
