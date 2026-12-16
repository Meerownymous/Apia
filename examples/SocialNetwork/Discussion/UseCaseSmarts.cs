using Apia.Memory;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion;

/// <summary>
/// Fluent composition of <see cref="ScopedUseCase{TWish, TOutcome}"/>: <c>memory.ScopedUseCase(…)</c>.
/// </summary>
public static class UseCaseSmarts
{
    /// <summary>The use case, run as the member who wishes it sees this memory.</summary>
    public static IUseCase<TWish, TOutcome> ScopedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsMemberId,
        Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
    ) =>
        new ScopedUseCase<TWish, TOutcome>(memory, wishAsMemberId, memoryAsUseCase);
}
