using Apia;
using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion;

/// <summary>
/// A use case that runs as the member who wishes it sees the memory, its queries answered through the given warps: a
/// post for followers is absent to everyone but its author and the author's followers.
/// </summary>
public sealed class ScopedUseCase<TWish, TOutcome>(
    IMemory memory,
    IWarps warps,
    Func<TWish, Guid> wishAsMemberId,
    Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
)
    : UseCaseEnvelope<TWish, TOutcome>(async wish =>
    {
        // Read past the branches, so that a use case deciding by reads by id alone takes no lock.
        var scopes = await MemberScopes(
            memory.Recall(),
            wishAsMemberId(wish)
        );
        return await memoryAsUseCase(
            new ScopedMemory(memory, warps, scopes)
        ).Run(wish);
    })
{
    /// <summary>The scopes of the member, who follows the authors the recall names.</summary>
    private static async Task<IScopes> MemberScopes(IRecall recall, Guid memberId) =>
        new DiscussionScopes(
            memberId,
            await recall.Matching<Follow>(follow => follow.FollowerId == memberId)
                .Select(follow => follow.FollowedId)
                .ToListAsync()
        );
}
