namespace Apia.File;

/// <summary>
/// The readers of one entity type's states up to a generation, known by the mark files
/// <c>&lt;Type&gt;.&lt;generation&gt;.reading</c> they hold open while they read.
/// </summary>
public sealed record Readers(string Type, long Generation);
