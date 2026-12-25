namespace Apia.File;

/// <summary>Bytes of a file to overwrite once the waiting readers have finished.</summary>
public sealed record Erasure(string File, long Offset, int Length, Readers Waiting);
