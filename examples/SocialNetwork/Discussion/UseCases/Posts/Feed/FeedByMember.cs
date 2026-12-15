using Apia;
using Apia.Memory;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion.UseCases.Posts.Feed;

/// <summary>Lists the posts of everyone a member follows, newest first.</summary>
public sealed class FeedByMember(IRecall recall)
    : UseCaseEnvelope<FeedByMember.Wish, IReadOnlyList<Post>>(async wish =>
    {
        var followedIds = await FollowedIds(recall, wish.MemberId);
        return await recall.Aggregate(
            new PostsByAuthorsQuery(followedIds)
        ).ToListAsync();
    })
{
    /// <summary>A member's wish to read what the members they follow have posted.</summary>
    public sealed record Wish(Guid MemberId);

    /// <summary>The id of every member whom the member follows.</summary>
    private static async Task<IReadOnlyCollection<Guid>> FollowedIds(IRecall recall, Guid memberId) => await
        recall.Entities<Follow>()
            .Matching(follow => follow.FollowerId == memberId)
            .Select(follow => follow.FollowedId)
            .ToListAsync();
}
