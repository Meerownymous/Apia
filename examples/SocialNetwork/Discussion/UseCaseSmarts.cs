using Apia.Memory;
using Apia.Query;
using SocialNetwork.UseCases;

namespace SocialNetwork.Discussion;

/// <summary>Fluent composition of <see cref="ScopedUseCase{TWish, TOutcome}"/>, wish and outcome taken from the use case.</summary>
public static class UseCaseSmarts
{
    /// <summary>The use case, run as the member the wish names sees this memory.</summary>
    public static IUseCase<TWish, TOutcome> ScopedUseCase<TWish, TOutcome>(
        this IMemory memory,
        IWarps warps,
        Func<TWish, Guid> wishAsMemberId,
        Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
    ) =>
        new ScopedUseCase<TWish, TOutcome>(memory, warps, wishAsMemberId, memoryAsUseCase);
}
