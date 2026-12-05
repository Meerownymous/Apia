namespace Apia.Tests.Query;

/// <summary>The answer of <see cref="AuthoredPostIds"/>: one author and the ids of their posts, in order.</summary>
public sealed record AuthoredPosts(Guid AuthorId, IReadOnlyList<Guid> PostIds);
