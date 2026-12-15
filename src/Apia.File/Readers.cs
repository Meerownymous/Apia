namespace Apia.File;

/// <summary>
/// The readers of the states under one name up to a generation, each known by a mark file it holds open.
/// </summary>
public sealed record Readers(string Directory, string Name, long Generation);
