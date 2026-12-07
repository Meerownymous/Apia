using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>A backend's own answer to <see cref="UserFeed"/>, picking the user's posts by a condition every backend evaluates, through its recall alone.</summary>
public sealed class ConditionedUserFeed : IAggregateWarp<UserFeed, UserPostSummary>
{
    public IEnumerable<Type> ReadTypes() => [];

    public async IAsyncEnumerable<UserPostSummary> Results(UserFeed query, IRecall recall, IConditions conditions)
    {
        await foreach (var summary in
            (await recall.Vault<User>().Entity(query.UserId)).Match(
                author => Summaries(author, query, recall),
                _ => AsyncEnumerable.Empty<UserPostSummary>()
            )
        )
            yield return summary;
    }

    private static async IAsyncEnumerable<UserPostSummary> Summaries(User author, UserFeed query, IRecall recall)
    {
        var posts = await recall.Vault<Post>().Matching(post => post.AuthorId == query.UserId).ToListAsync();
        var comments = await recall.Vault<Comment>().All().ToListAsync();
        foreach (var post in posts.OrderByDescending(post => post.CreatedAt).Take(query.Limit))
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
