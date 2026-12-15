namespace Apia.File;

/// <summary>Where the bytes of one stored entity lie in a file, and the version they hold.</summary>
public sealed record StoredPlace(string File, Guid Version, long Offset, int Length);
