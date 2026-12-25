namespace Apia.File;

/// <summary>The place of one stored entity's bytes in a file, and its version.</summary>
public sealed record StoredPlace(string File, Guid Version, long Offset, int Length);
