using Apia.Memory;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A warp of <see cref="UserFeedQuery"/> picking the user's posts by a condition, through its recall.</summary>
public sealed class ConditionedUserFeedWarp() : UserFeedQuery.WarpEnvelope(
    (userId, limit, recall, _) => Feed(userId, limit, recall)
)
{
    private static async IAsyncEnumerable<UserPostSummary> Feed(Guid userId, int limit, IRecall recall)
    {
        await foreach (var summary in
            await recall.Entity<User>(userId)
                .Match(
                    author => Summaries(author, limit, recall),
                    _ => AsyncEnumerable.Empty<UserPostSummary>()
                )
        )
            yield return summary;
    }

    private static async IAsyncEnumerable<UserPostSummary> Summaries(User author, int limit, IRecall recall)
    {
        var posts = await recall.Matching<Post>(post => post.AuthorId == author.UserId)
            .ToListAsync();
        var comments = await recall.All<Comment>()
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
