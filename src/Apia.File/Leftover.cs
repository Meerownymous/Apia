namespace Apia.File;

/// <summary>File to delete once the waiting readers have finished.</summary>
public sealed record Leftover(string File, Readers Waiting);
