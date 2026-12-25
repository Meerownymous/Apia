namespace Apia.File;

/// <summary>Bytes of a file that are overwritten once the waiting readers have finished.</summary>
public sealed record Erasure(string File, long Offset, int Length, Readers Waiting);
