using Apia;
using Apia.Memory;
using Apia.Query;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.Discussion.UseCases.Posts.Feed;

/// <summary>Every post by an author the member follows, newest first.</summary>
public sealed class FeedByMemberQuery(Guid memberId) : AggregateQueryEnvelope<Post>(
    new TermedAggregateQuery<FeedByMemberQuery.Terms, Post>(
        new Terms(memberId),
        Feed
    )
)
{
    /// <summary>The member whose feed the query reads.</summary>
    public sealed record Terms(Guid MemberId);

    /// <summary>The posts by the authors the member follows, newest first.</summary>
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
