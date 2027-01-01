using Apia.Memory;
using Eluvion;
using Eluvion.Craft;
using Eluvion.Seed;
using Eluvion.UseCase;

namespace Timelines.Eluvion.UseCases;

/// <summary>Use case that runs in one person's memory, where they don't see what others own.</summary>
public sealed class OwnedUseCase<TWish, TOutcome>(
    IMemory memory,
    Func<TWish, Guid> wishAsOwnerId,
    Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
)
    : UseCaseEnvelope<TWish, TOutcome>(seed =>
        seed.Craft(
            new AsCraft<TWish, TOutcome>((wish, cancel) =>
                new global::Timelines.UseCases.OwnedUseCase<TWish, TOutcome>(
                    memory,
                    wishAsOwnerId,
                    scoped =>
                        new global::Timelines.UseCases.AsUseCase<TWish, TOutcome>(inner =>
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
    /// <summary>Use case that runs in this memory as the person named in the wish.</summary>
    public static IUseCase<TWish, TOutcome> OwnedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsOwnerId,
        Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
    ) =>
        new OwnedUseCase<TWish, TOutcome>(memory, wishAsOwnerId, memoryAsUseCase);
}
