namespace Apia.Tests.Entities;

/// <summary>A comment of an author on a post.</summary>
public sealed record Comment(
    Guid CommentId,
    Guid PostId,
    Guid AuthorId,
    string Text,
    DateTime CreatedAt
);
