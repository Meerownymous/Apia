namespace Apia.File;

/// <summary>A file no current state uses any longer, deleted once the readers of the states that used it have finished.</summary>
public sealed record Leftover(string File, Readers Waiting);
