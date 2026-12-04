using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>
/// The user's personal feed — posts by the user, most recent first, with comment counts. The user and
/// the limit it asks for are readable, so that an override supplied for this query can answer what was
/// asked.
/// </summary>
public sealed record UserFeed(Guid UserId, int Limit) : IAggregateQuery<UserPostSummary>
{
    public IEnumerable<Type> ReadTypes() => new[] { typeof(User), typeof(Post), typeof(Comment) };

    public async IAsyncEnumerable<UserPostSummary> Results(IRecall recall)
    {
        await foreach (var summary in
            (await recall.Vault<User>().Entity(UserId)).Match(
                author => Summaries(author, recall),
                _ => AsyncEnumerable.Empty<UserPostSummary>()))
            yield return summary;
    }

    private async IAsyncEnumerable<UserPostSummary> Summaries(User author, IRecall recall)
    {
        var posts = await recall.Vault<Post>().All().Where(post => post.AuthorId == UserId).ToListAsync();
        var comments = await recall.Vault<Comment>().All().ToListAsync();
        foreach (var post in posts.OrderByDescending(post => post.CreatedAt).Take(Limit))
            yield return new UserPostSummary(
                PostId: post.PostId,
                AuthorName: author.Username,
                Content: post.Content,
                LikeCount: post.LikeCount,
                CommentCount: comments.Count(comment => comment.PostId == post.PostId),
                CreatedAt: post.CreatedAt);
    }
}
