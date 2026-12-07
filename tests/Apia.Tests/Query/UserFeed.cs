using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>The user's feed: their posts, most recent first, with comment counts; user and limit are readable for a warp.</summary>
public sealed class UserFeed(Guid userId, int limit) : AggregateQueryEnvelope<UserPostSummary>(
    recall => Feed(userId, limit, recall)
)
{
// A warp reads these values; the getters stay until a warp receives them another way.
#pragma warning disable APIA1010
    public Guid UserId { get; } = userId;

    public int Limit { get; } = limit;
#pragma warning restore APIA1010

    private static async IAsyncEnumerable<UserPostSummary> Feed(Guid userId, int limit, IRecall recall)
    {
        await foreach (var summary in
            await recall.Vault<User>().Entity(userId).Match(
                author => Summaries(author, limit, recall),
                _ => AsyncEnumerable.Empty<UserPostSummary>()
            )
        )
            yield return summary;
    }

    private static async IAsyncEnumerable<UserPostSummary> Summaries(User author, int limit, IRecall recall)
    {
        var posts = await recall.Vault<Post>().All().Where(post => post.AuthorId == author.UserId).ToListAsync();
        var comments = await recall.Vault<Comment>().All().ToListAsync();
        foreach (var post in posts.OrderByDescending(post => post.CreatedAt).Take(limit))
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
