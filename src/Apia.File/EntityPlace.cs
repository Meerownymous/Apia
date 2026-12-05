namespace Apia.File;

/// <summary>Where one entity lies in its type's file: id, stored version, byte offset and length.</summary>
public sealed record EntityPlace(Guid Id, Guid Version, long Offset, int Length);
