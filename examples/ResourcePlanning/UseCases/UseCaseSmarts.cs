using Apia.Memory;

namespace ResourcePlanning.UseCases;

/// <summary>
/// Fluent composition of <see cref="IUseCase{TRequest, TOutcome}"/>, wish and outcome taken from the use case:
/// <c>memory.ScopedUseCase(wish => wish.ManagerId, scopedMemory => new AllocationCreation(scopedMemory.Branches()))</c>.
/// </summary>
public static class UseCaseSmarts
{
    /// <summary>The use case, run in this memory as the employee the wish names sees it.</summary>
    public static IUseCase<TWish, TOutcome> ScopedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsEmployeeId,
        Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
    ) =>
        new ScopedUseCase<TWish, TOutcome>(memory, wishAsEmployeeId, memoryAsUseCase);
}
