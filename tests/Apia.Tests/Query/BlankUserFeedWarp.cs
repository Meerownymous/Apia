using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="UserFeedQuery"/> answering blank posts by the user, as many as the limit.</summary>
public sealed class BlankUserFeedWarp() : AggregateWarpEnvelope<UserFeedQuery.Terms, UserPostSummary>(
    (terms, _, _) => BlankSummaries(terms),
    scopes =>
        scopes.Covers<User>()
            || scopes.Covers<Post>()
            || scopes.Covers<Comment>()
)
{
    /// <summary>Blank summaries named for the user of the terms, as many as their limit.</summary>
    private static IAsyncEnumerable<UserPostSummary> BlankSummaries(UserFeedQuery.Terms terms) =>
        Enumerable
            .Range(0, terms.Limit)
            .Select(_ => new UserPostSummary(
                PostId: Guid.Empty,
                AuthorName: terms.UserId.ToString(),
                Content: string.Empty,
                LikeCount: 0,
                CommentCount: 0,
                CreatedAt: DateTime.UnixEpoch
            )).ToAsyncEnumerable();
}
