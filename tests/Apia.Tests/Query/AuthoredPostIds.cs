namespace Apia.Tests.Query;

/// <summary>Author and the sorted ids of their posts.</summary>
public sealed record AuthoredPostIds(Guid AuthorId, IReadOnlyList<Guid> PostIds);
