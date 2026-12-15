namespace Apia.File;

/// <summary>The overwriting of some bytes of a file, due after its waiting readers.</summary>
public sealed record Erasure(string File, long Offset, int Length, Readers Waiting);
