namespace Apia.File;

/// <summary>Where the bytes of one stored entity lie: the file, the offset and the length, and the version they hold.</summary>
public sealed record StoredPlace(string File, Guid Version, long Offset, int Length);
