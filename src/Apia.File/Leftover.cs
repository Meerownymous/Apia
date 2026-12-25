namespace Apia.File;

/// <summary>A file that is deleted once the waiting readers have finished.</summary>
public sealed record Leftover(string File, Readers Waiting);
