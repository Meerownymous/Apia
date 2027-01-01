using Apia;
using Apia.Memory;
using Apia.Memory.Scope;
using SocialNetwork.SocialGraph.UseCases.Follows;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion;

/// <summary>Use case that runs with the scopes of the member who makes the wish.</summary>
public sealed class ScopedUseCase<TWish, TOutcome>(
    IMemory memory,
    Func<TWish, Guid> wishAsMemberId,
    Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
)
    : UseCaseEnvelope<TWish, TOutcome>(async wish =>
    {
        var scopes = await MemberScopes(
            memory.Recall(),
            wishAsMemberId(wish)
        );
        return await memoryAsUseCase(memory.Scoped(scopes))
            .Run(wish);
    })
{
    private static async Task<IScopes> MemberScopes(IRecall recall, Guid memberId) =>
        new DiscussionScopes(
            memberId,
            await recall.Entities<Follow>()
                .Matching(follow => follow.FollowerId == memberId)
                .Select(follow => follow.FollowedId)
                .ToListAsync()
        );
}

/// <summary>
/// Method that wraps a use case: <c>memory.ScopedUseCase(…)</c>.
/// </summary>
public static partial class UseCaseSmarts
{
    /// <summary>Use case that runs in this memory with the scopes of the member who makes the wish.</summary>
    public static IUseCase<TWish, TOutcome> ScopedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsMemberId,
        Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
    ) =>
        new ScopedUseCase<TWish, TOutcome>(memory, wishAsMemberId, memoryAsUseCase);
}
