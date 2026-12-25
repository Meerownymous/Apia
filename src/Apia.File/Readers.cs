namespace Apia.File;

/// <summary>Readers of a generation and all earlier ones, each with an open mark file.</summary>
public sealed record Readers(string Directory, string Name, long Generation);
