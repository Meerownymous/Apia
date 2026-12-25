using Apia.Memory;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion;

/// <summary>
/// A method that wraps a use case, so that its wish and outcome need not be written: <c>memory.ScopedUseCase(…)</c>.
/// </summary>
public static class UseCaseSmarts
{
    /// <summary>The use case, run in this memory with the scopes of the member who wishes it.</summary>
    public static IUseCase<TWish, TOutcome> ScopedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsMemberId,
        Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
    ) =>
        new ScopedUseCase<TWish, TOutcome>(memory, wishAsMemberId, memoryAsUseCase);
}
