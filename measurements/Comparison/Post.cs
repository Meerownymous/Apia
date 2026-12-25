namespace Comparison;

/// <summary>Post of an author.</summary>
public sealed record Post(Guid PostId, Guid AuthorId, string Content, int LikeCount, DateTime CreatedAt);
