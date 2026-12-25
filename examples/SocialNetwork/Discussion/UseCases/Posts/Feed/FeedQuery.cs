using Apia;
using Apia.Memory;
using Apia.Query;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.Discussion.UseCases.Posts.Feed;

/// <summary>Posts of all authors a member follows, newest first.</summary>
public sealed class FeedQuery(Guid memberId) : AggregateQueryEnvelope<Post>(
    new TermedAggregateQuery<FeedQuery.Terms, Post>(
        new Terms(memberId),
        Feed
    )
)
{
    /// <summary>Member who follows the authors.</summary>
    public sealed record Terms(Guid MemberId);

    private static async IAsyncEnumerable<Post> Feed(Terms terms, IRecall recall)
    {
        var followedIds = await recall.Entities<Follow>()
            .Matching(follow => follow.FollowerId == terms.MemberId)
            .Select(follow => follow.FollowedId)
            .ToHashSetAsync();
        await foreach (var post in
            recall.Entities<Post>()
                .Matching(post => followedIds.Contains(post.AuthorId))
                .OrderByDescending(post => post.PostedAt)
                .ThenBy(post => post.PostId)
        )
            yield return post;
    }
}
