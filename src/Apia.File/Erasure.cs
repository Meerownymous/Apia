namespace Apia.File;

/// <summary>The overwriting of some bytes of a file, due after the given readers.</summary>
public sealed record Erasure(string File, long Offset, int Length, Readers Waiting);
