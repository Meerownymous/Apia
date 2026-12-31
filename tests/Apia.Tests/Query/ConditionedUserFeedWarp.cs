using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>Warp of <see cref="UserFeedQuery"/> that reads through its recall, with a condition.</summary>
public sealed class ConditionedUserFeedWarp() : AggregateWarpEnvelope<UserFeedQuery.Terms, UserPostSummary>(
#pragma warning disable APIA7003_WarpRecall // stands for a warp that reads through its recall
    (terms, recall, _) => Feed(terms, recall)
#pragma warning restore APIA7003_WarpRecall
)
{
    private static async IAsyncEnumerable<UserPostSummary> Feed(UserFeedQuery.Terms terms, IRecall recall)
    {
        await foreach (var summary in
            await recall.Entities<User>()
                .Entity(terms.UserId)
                .Match(
                    author => Summaries(author, terms.Limit, recall),
                    _ => AsyncEnumerable.Empty<UserPostSummary>()
                )
        )
            yield return summary;
    }

    private static async IAsyncEnumerable<UserPostSummary> Summaries(User author, int limit, IRecall recall)
    {
        var posts = await recall.Entities<Post>()
            .Matching(post => post.AuthorId == author.UserId)
            .ToListAsync();
        var comments = await recall.Entities<Comment>()
            .All()
            .ToListAsync();
        foreach (var post in
            posts.OrderByDescending(post => post.CreatedAt)
                .Take(limit)
        )
            yield return new UserPostSummary(
                PostId: post.PostId,
                AuthorName: author.Username,
                Content: post.Content,
                LikeCount: post.LikeCount,
                CommentCount: comments.Count(comment => comment.PostId == post.PostId),
                CreatedAt: post.CreatedAt
            );
    }
}
