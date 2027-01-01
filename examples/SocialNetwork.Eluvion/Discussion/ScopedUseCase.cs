using Apia.Memory;
using Eluvion;
using Eluvion.Craft;
using Eluvion.Seed;
using Eluvion.UseCase;

namespace SocialNetwork.Eluvion.Discussion;

/// <summary>Use case that runs with the scopes of the member who makes the wish.</summary>
public sealed class ScopedUseCase<TWish, TOutcome>(
    IMemory memory,
    Func<TWish, Guid> wishAsMemberId,
    Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
)
    : UseCaseEnvelope<TWish, TOutcome>(seed =>
        seed.Craft(
            new AsCraft<TWish, TOutcome>((wish, cancel) =>
                new SocialNetwork.Discussion.ScopedUseCase<TWish, TOutcome>(
                    memory,
                    wishAsMemberId,
                    scoped =>
                        new SocialNetwork.UseCases.AsUseCase<TWish, TOutcome>(inner =>
                            memoryAsUseCase(scoped)
                                .Yield(inner, cancel)
                        )
                ).Run(wish)
            )
        )
    );

/// <summary>Method that wraps a use case.</summary>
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
