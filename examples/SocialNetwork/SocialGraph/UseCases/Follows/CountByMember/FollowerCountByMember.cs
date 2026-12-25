using Apia.Memory;
using Apia.Query;
using SocialNetwork.UseCases;

namespace SocialNetwork.SocialGraph.UseCases.Follows.CountByMember;

/// <summary>Counts the followers of a member.</summary>
public sealed class FollowerCountByMember(IRecall socialGraph) : UseCaseEnvelope<FollowerCountByMember.Wish, int>(wish =>
    socialGraph.Projection(
        new CountQuery<Follow>(follow => follow.FollowedId == wish.MemberId)
    )
)
{
    /// <summary>A wish to know how many members follow a member.</summary>
    public sealed record Wish(Guid MemberId);
}
