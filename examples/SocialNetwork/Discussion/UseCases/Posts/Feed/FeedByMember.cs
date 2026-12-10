using Apia;
using Apia.Memory;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion.UseCases.Posts.Feed;

/// <summary>Lists the posts of everyone a member follows, newest first.</summary>
public sealed class FeedByMember(IRecall socialGraph, IRecall discussion)
    : UseCaseEnvelope<FeedByMember.Wish, IReadOnlyList<Post>>(async wish =>
    {
        var followedIds = await FollowedIds(socialGraph, wish.MemberId);
        return await discussion.Aggregate(
            new PostsByAuthorsQuery(followedIds)
        )
            .ToListAsync();
    })
{
    /// <summary>A member's wish to read what the members they follow have posted.</summary>
    public sealed record Wish(Guid MemberId);

    /// <summary>The id of every member whom the member follows.</summary>
    private static async Task<IReadOnlyCollection<Guid>> FollowedIds(IRecall socialGraph, Guid memberId) => await
        socialGraph.Matching<Follow>(follow => follow.FollowerId == memberId)
            .Select(follow => follow.FollowedId)
            .ToListAsync();
}
