namespace Apia.File;

/// <summary>Bytes of a file that no index names any longer, to be overwritten with spaces.</summary>
public sealed record Erasure(string File, long Offset, int Length);
