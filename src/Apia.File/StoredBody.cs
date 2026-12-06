namespace Apia.File;

/// <summary>The bytes an entity is stored as, and the version it is stored at.</summary>
public sealed record StoredBody(Guid Version, byte[] Body);
