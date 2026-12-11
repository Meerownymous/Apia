namespace Apia.Tests.Entities;

/// <summary>A post of an author, with the number of its likes.</summary>
public sealed record Post(
    Guid PostId,
    Guid AuthorId,
    string Content,
    int LikeCount,
    DateTime CreatedAt
);
