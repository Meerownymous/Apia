namespace Apia.File;

/// <summary>
/// Where one entity of a type lies in that type's file, as the index at the file's head names it: the
/// id it is stored under, the version it is stored at, the offset its own bytes begin at and how many of
/// them there are.
/// </summary>
public sealed record EntityPlace(Guid Id, Guid Version, long Offset, int Length);
