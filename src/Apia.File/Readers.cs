namespace Apia.File;

/// <summary>The readers of a generation and of all earlier ones, each with an open mark file.</summary>
public sealed record Readers(string Directory, string Name, long Generation);
