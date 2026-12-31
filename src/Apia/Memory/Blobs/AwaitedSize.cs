namespace Apia.Memory.Blobs;

/// <summary>Size of raw data that arrives in parts, and the size of a part.</summary>
// The last part may be smaller.
public sealed record AwaitedSize(long Bytes, int PartBytes);
