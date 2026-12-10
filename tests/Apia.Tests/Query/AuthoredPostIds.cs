namespace Apia.Tests.Query;

/// <summary>An author and the ids of their posts, in order.</summary>
public sealed record AuthoredPostIds(Guid AuthorId, IReadOnlyList<Guid> PostIds);
