namespace Apia.File;

/// <summary>
/// Bytes of a file that no index names any longer, overwritten with spaces once the readers of the states
/// that named them have finished.
/// </summary>
public sealed record Erasure(string File, long Offset, int Length, Readers Waiting);
