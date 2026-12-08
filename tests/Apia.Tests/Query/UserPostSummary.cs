namespace Apia.Tests.Query;

/// <summary>One entry of a <see cref="UserFeedQuery"/>: a post as the feed presents it.</summary>
public sealed record UserPostSummary(
    Guid PostId,
    string AuthorName,
    string Content,
    int LikeCount,
    int CommentCount,
    DateTime CreatedAt
);
