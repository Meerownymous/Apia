using Apia;
using Apia.Query;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.SocialGraph.UseCases.Follows.CountByMember;

/// <summary>The number of members who follow the given one.</summary>
public sealed class FollowerCountByMemberQuery(Guid memberId) : ProjectionQueryEnvelope<int>(
    new TermedProjectionQuery<FollowerCountByMemberQuery.Terms, int>(
        new Terms(memberId),
        async (terms, recall) =>
            await recall.Entities<Follow>()
                .Matching(follow => follow.FollowedId == terms.MemberId)
                .CountAsync()
    )
)
{
    /// <summary>The member whose followers the query counts.</summary>
    public sealed record Terms(Guid MemberId);
}
