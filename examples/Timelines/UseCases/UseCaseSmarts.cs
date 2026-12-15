using Apia.Memory;

namespace Timelines.UseCases;

/// <summary>
/// Fluent composition of <see cref="IUseCase{TRequest, TOutcome}"/>, wish and outcome taken from the use case:
/// <c>memory.OwnedUseCase(wish => wish.OwnerId, owned => new PostTagging(owned.Memorizing()))</c>.
/// </summary>
public static class UseCaseSmarts
{
    /// <summary>The use case, run in this memory as the person the wish names sees it.</summary>
    public static IUseCase<TWish, TOutcome> OwnedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsOwnerId,
        Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
    ) =>
        new OwnedUseCase<TWish, TOutcome>(memory, wishAsOwnerId, memoryAsUseCase);
}
