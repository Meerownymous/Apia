using Apia.Memory;
using SocialNetwork.UseCases;

namespace SocialNetwork.SocialGraph.UseCases.Follows.CountByMember;

/// <summary>Counts the followers of a member.</summary>
public sealed class FollowerCountByMember(IRecall socialGraph) : UseCaseEnvelope<FollowerCountByMember.Wish, int>(wish =>
    socialGraph.Projection(
        new FollowerCountByMemberQuery(wish.MemberId)
    )
)
{
    /// <summary>A wish to see how many follow a member.</summary>
    public sealed record Wish(Guid MemberId);
}
