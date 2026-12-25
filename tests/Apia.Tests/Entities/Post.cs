namespace Apia.Tests.Entities;

/// <summary>Post of an author, with its number of likes.</summary>
public sealed record Post(
    Guid PostId,
    Guid AuthorId,
    string Content,
    int LikeCount,
    DateTime CreatedAt
);
