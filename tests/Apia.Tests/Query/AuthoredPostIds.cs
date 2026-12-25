namespace Apia.Tests.Query;

/// <summary>An author and the sorted ids of their posts.</summary>
public sealed record AuthoredPostIds(Guid AuthorId, IReadOnlyList<Guid> PostIds);
