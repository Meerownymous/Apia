namespace Apia.File;

/// <summary>
/// The readers of the states under one name up to a generation, known by the mark files
/// <c>&lt;name&gt;.&lt;generation&gt;.reading</c> they hold open in its directory while they read.
/// </summary>
public sealed record Readers(string Directory, string Name, long Generation);
