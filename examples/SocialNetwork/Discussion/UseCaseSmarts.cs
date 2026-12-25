using Apia.Memory;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion;

/// <summary>
/// Method that wraps a use case: <c>memory.ScopedUseCase(…)</c>.
/// </summary>
public static class UseCaseSmarts
{
    /// <summary>Use case, run in this memory with the scopes of the member who wishes it.</summary>
    public static IUseCase<TWish, TOutcome> ScopedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsMemberId,
        Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
    ) =>
        new ScopedUseCase<TWish, TOutcome>(memory, wishAsMemberId, memoryAsUseCase);
}
