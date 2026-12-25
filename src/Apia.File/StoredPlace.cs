namespace Apia.File;

/// <summary>Place of an entity's bytes in a file, with its version.</summary>
public sealed record StoredPlace(string File, Guid Version, long Offset, int Length);
