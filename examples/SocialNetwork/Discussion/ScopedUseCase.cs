using Apia;
using Apia.Memory;
using Apia.Memory.Scope;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion;

/// <summary>A use case that runs with the scopes of the member who wishes it.</summary>
public sealed class ScopedUseCase<TWish, TOutcome>(
    IMemory memory,
    Func<TWish, Guid> wishAsMemberId,
    Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
)
    : UseCaseEnvelope<TWish, TOutcome>(async wish =>
    {
        // The follows are read through the recall and not the branch, so a use case that reads only by id takes no
        // lock.
        var scopes = await MemberScopes(
            memory.Recall(),
            wishAsMemberId(wish)
        );
        return await memoryAsUseCase(
            memory.Scoped(scopes)
        ).Run(wish);
    })
{
    /// <summary>The scopes of the member, made from their follows.</summary>
    private static async Task<IScopes> MemberScopes(IRecall recall, Guid memberId) =>
        new DiscussionScopes(
            memberId,
            await recall.Entities<Follow>()
                .Matching(follow => follow.FollowerId == memberId)
                .Select(follow => follow.FollowedId)
                .ToListAsync()
        );
}
