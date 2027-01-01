using Apia.Memory;
using Apia.Query;
using Eluvion.Craft;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.Eluvion.SocialGraph.UseCases.Follows.CountByMember;

/// <summary>Number of followers of the member in the wish.</summary>
public sealed class FollowerCount(IRecall recall) : CraftEnvelope<FollowerCountByMember.Wish, int>(wish =>
    recall.Projection(new CountQuery<Follow>(follow => follow.FollowedId == wish.MemberId))
);
