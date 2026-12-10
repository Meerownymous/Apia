namespace Apia.Tests.Query;

/// <summary>A post in a feed, with its author's name and its counts.</summary>
public sealed record UserPostSummary(
    Guid PostId,
    string AuthorName,
    string Content,
    int LikeCount,
    int CommentCount,
    DateTime CreatedAt
);
