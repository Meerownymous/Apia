using Apia.Memory;

namespace Timelines.UseCases;

/// <summary>A method that wraps a use case, so that its wish and outcome need not be written.</summary>
// Example: <c>memory.OwnedUseCase(wish => wish.OwnerId, owned => new PostTagging(owned.Memorizing()))</c>.
public static class UseCaseSmarts
{
    /// <summary>The use case, run in this memory as the person that the wish names.</summary>
    public static IUseCase<TWish, TOutcome> OwnedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsOwnerId,
        Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
    ) =>
        new OwnedUseCase<TWish, TOutcome>(memory, wishAsOwnerId, memoryAsUseCase);
}
