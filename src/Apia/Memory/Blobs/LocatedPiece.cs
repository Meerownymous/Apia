namespace Apia.Memory.Blobs;

/// <summary>Location of a piece of raw data, and the place of its first byte in the whole.</summary>
public sealed record LocatedPiece(Guid Location, long From);
