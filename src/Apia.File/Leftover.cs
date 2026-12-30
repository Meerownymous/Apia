namespace Apia.File;

/// <summary>File that is deleted once the waiting readers have finished.</summary>
public sealed record Leftover(string File, Readers Waiting);
