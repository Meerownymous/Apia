namespace Apia.File;

/// <summary>The deletion of a file, due after its waiting readers.</summary>
public sealed record Leftover(string File, Readers Waiting);
