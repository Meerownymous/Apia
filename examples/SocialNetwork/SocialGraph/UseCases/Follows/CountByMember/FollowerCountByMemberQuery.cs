using Apia;
using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using SocialNetwork.SocialGraph.UseCases.Follows;

namespace SocialNetwork.SocialGraph.UseCases.Follows.CountByMember;

/// <summary>The number of members who follow the given one.</summary>
public sealed class FollowerCountByMemberQuery(Guid memberId) : ProjectionQueryEnvelope<int>(recall =>
    recall.Matching<Follow>(follow => follow.FollowedId == memberId)
        .CountAsync()
        .AsTask()
)
{
    private readonly Guid memberId = memberId;

    /// <summary>A warp of <see cref="FollowerCountByMemberQuery"/>, handed the member the query asks about.</summary>
    public abstract class WarpEnvelope(Func<Guid, IRecall, Task<int>> answer, Func<IScopes, bool> bypasses)
        : IProjectionWarp<FollowerCountByMemberQuery, int>
    {
        public bool Bypasses(IScopes scopes) => bypasses(scopes);

        public Task<int> Result(FollowerCountByMemberQuery query, IRecall recall) => answer(query.memberId, recall);
    }
}
