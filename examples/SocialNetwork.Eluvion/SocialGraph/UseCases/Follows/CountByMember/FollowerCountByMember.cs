using Apia.Memory;
using Eluvion.Seed;
using Eluvion.UseCase;

namespace SocialNetwork.Eluvion.SocialGraph.UseCases.Follows.CountByMember;

/// <summary>Counts the followers of a member.</summary>
public sealed class FollowerCountByMember(IRecall socialGraph) : UseCaseEnvelope<FollowerCountByMember.Wish, int>(seed =>
    seed
        .Craft(new FollowerCount(socialGraph))
)
{
    /// <summary>Wish to know how many followers a member has.</summary>
    public sealed record Wish(Guid MemberId);
}
