namespace Apia.Tests.Query;

/// <summary>A post in a feed, with the name of its author and its counts of likes and comments.</summary>
public sealed record UserPostSummary(
    Guid PostId,
    string AuthorName,
    string Content,
    int LikeCount,
    int CommentCount,
    DateTime CreatedAt
);
