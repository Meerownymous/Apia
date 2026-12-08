using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="UserFeedQuery"/>, answered from the question alone.</summary>
public sealed class HandWrittenUserFeed() : UserFeedQuery.WarpEnvelope(
    (userId, limit, _, _) =>
        Enumerable
            .Range(0, limit)
            .Select(_ => new UserPostSummary(
                PostId: Guid.Empty,
                AuthorName: userId.ToString(),
                Content: string.Empty,
                LikeCount: 0,
                CommentCount: 0,
                CreatedAt: DateTime.UnixEpoch
            ))
            .ToAsyncEnumerable(),
    typeof(User), typeof(Post), typeof(Comment)
);
