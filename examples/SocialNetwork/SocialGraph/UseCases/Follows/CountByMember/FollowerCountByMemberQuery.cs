using Apia;
using Apia.Query;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.SocialGraph.UseCases.Follows.CountByMember;

/// <summary>The number of members who follow the given one.</summary>
public sealed class FollowerCountByMemberQuery(Guid memberId) : ProjectionQueryEnvelope<int>(recall =>
    recall.Matching<Follow>(follow => follow.FollowedId == memberId)
        .CountAsync()
        .AsTask()
);
