using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="UserFeedQuery"/> answering blank posts by the user, as many as the limit.</summary>
public sealed class BlankUserFeedWarp() : AggregateWarpEnvelope<UserFeedQuery.Terms, UserPostSummary>(
    (terms, _, scopes) =>
    {
        // It stands for a statement over users, posts and comments, so it asks their scopes.
        new IsInScope<User>(scopes)
            .Statement();
        new IsInScope<Post>(scopes)
            .Statement();
        new IsInScope<Comment>(scopes)
            .Statement();
        return BlankSummaries(terms);
    }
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
