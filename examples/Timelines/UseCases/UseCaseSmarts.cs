using Apia.Memory;

namespace Timelines.UseCases;

/// <summary>Method that wraps a use case.</summary>
// Example: <c>memory.OwnedUseCase(wish => wish.OwnerId, owned => new PostTagging(owned.Memorizing()))</c>.
public static class UseCaseSmarts
{
    /// <summary>Use case that runs in this memory as the person named in the wish.</summary>
    public static IUseCase<TWish, TOutcome> OwnedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsOwnerId,
        Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
    ) =>
        new OwnedUseCase<TWish, TOutcome>(memory, wishAsOwnerId, memoryAsUseCase);
}
