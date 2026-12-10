using Apia.Memory.Scope;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="UserFeedQuery"/> answering blank posts by the user, as many as the limit.</summary>
public sealed class BlankUserFeedWarp() : UserFeedQuery.WarpEnvelope(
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
    scopes =>
        !scopes.Covers<User>()
            && !scopes.Covers<Post>()
            && !scopes.Covers<Comment>()
);
