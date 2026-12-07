using Apia.Memory;
using Apia.Memory.Vault;
using Apia.Query;
using Apia.Tests.Entities;

namespace Apia.Tests.Query;

/// <summary>The user's feed: their posts, most recent first, with comment counts.</summary>
public sealed class UserFeedQuery(Guid userId, int limit) : AggregateQueryEnvelope<UserPostSummary>(
    recall => Feed(userId, limit, recall)
)
{
    private readonly Guid userId = userId;
    private readonly int limit = limit;

    /// <summary>A warp of <see cref="UserFeedQuery"/>, handed the user and the limit the query asks with.</summary>
    public abstract class WarpEnvelope : IAggregateWarp<UserFeedQuery, UserPostSummary>
    {
        private readonly Func<Guid, int, IRecall, IConditions, IAsyncEnumerable<UserPostSummary>> answer;
        private readonly Type[] read;

        /// <summary>The warp answering as the lambda does, whose own statement reads the given types.</summary>
        public WarpEnvelope(
            Func<Guid, int, IRecall, IConditions, IAsyncEnumerable<UserPostSummary>> answer, params Type[] read
        )
        {
            this.answer = answer;
            this.read = read;
        }

        public IEnumerable<Type> ReadTypes() => read;

        public IAsyncEnumerable<UserPostSummary> Results(UserFeedQuery query, IRecall recall, IConditions conditions) =>
            answer(query.userId, query.limit, recall, conditions);
    }

    private static async IAsyncEnumerable<UserPostSummary> Feed(Guid userId, int limit, IRecall recall)
    {
        await foreach (var summary in
            await recall.Vault<User>()
                .Entity(userId)
                .Match(
                    author => Summaries(author, limit, recall),
                    _ => AsyncEnumerable.Empty<UserPostSummary>()
                )
        )
            yield return summary;
    }

    private static async IAsyncEnumerable<UserPostSummary> Summaries(User author, int limit, IRecall recall)
    {
        var posts = await recall.Vault<Post>()
            .All()
            .Where(post => post.AuthorId == author.UserId)
            .ToListAsync();
        var comments = await recall.Vault<Comment>()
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
