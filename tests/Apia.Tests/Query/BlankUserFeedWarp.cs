using Apia.Memory.Scope;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="UserFeedQuery"/> that gives empty posts of the user, as many as the limit.</summary>
public sealed class BlankUserFeedWarp() : AggregateWarpEnvelope<UserFeedQuery.Terms, UserPostSummary>(
    (terms, _, scopes) =>
    {
        // It stands for a statement that reads users, posts and comments, so it asks for their scopes.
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
    /// <summary>Empty summaries with the name of the user, as many as the limit.</summary>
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
