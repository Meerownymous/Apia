using Apia;
using Apia.Query;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.SocialGraph.UseCases.Members.FollowerCount;

/// <summary>The number of follows that a member is followed by.</summary>
public sealed class FollowerCountByMemberQuery(Guid memberId) : ProjectionQueryEnvelope<int>(recall =>
    recall.Matching<Follow>(follow => follow.FollowedId == memberId)
        .CountAsync()
        .AsTask()
);
