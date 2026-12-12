using Apia;
using Apia.Memory;
using Apia.Memory.Entities;
using Apia.Memory.Scope;
using Apia.Query;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.Discussion.UseCases.Posts.Feed;

/// <summary>Every post by an author the member follows, newest first.</summary>
public sealed class FeedByMemberQuery(Guid memberId) : AggregateQueryEnvelope<Post>(
    recall => Feed(recall, memberId)
)
{
    private readonly Guid memberId = memberId;

    /// <summary>A warp of <see cref="FeedByMemberQuery"/>, handed the member the query asks about.</summary>
    public abstract class WarpEnvelope(
        Func<Guid, IRecall, ICondition<Post>, IAsyncEnumerable<Post>> answer,
        Func<IScopes, bool> bypasses
    )
        : IAggregateWarp<FeedByMemberQuery, Post>
    {
        public bool Bypasses(IScopes scopes) => bypasses(scopes);

        public IAsyncEnumerable<Post> Results(FeedByMemberQuery query, IRecall recall, ICondition<Post> condition) =>
            answer(query.memberId, recall, condition);
    }

    /// <summary>The posts by the authors the member follows, newest first.</summary>
    private static async IAsyncEnumerable<Post> Feed(IRecall recall, Guid memberId)
    {
        var followedIds = await recall.Matching<Follow>(follow => follow.FollowerId == memberId)
            .Select(follow => follow.FollowedId)
            .ToHashSetAsync();
        await foreach (var post in
            recall.Matching<Post>(post => followedIds.Contains(post.AuthorId))
                .OrderByDescending(post => post.PostedAt)
                .ThenBy(post => post.PostId)
        )
            yield return post;
    }
}
