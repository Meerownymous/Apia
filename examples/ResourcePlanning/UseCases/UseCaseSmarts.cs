using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace ResourcePlanning.UseCases;

/// <summary>
/// Fluent composition of <see cref="IUseCase{TRequest, TOutcome}"/>, wish and outcome taken from the use case:
/// <c>memory.ScopedUseCase(wish => wish.ViewerId, scopedMemory => new EmployeesByPeakLoad(scopedMemory.Recall()))</c>.
/// </summary>
public static class UseCaseSmarts
{
    /// <summary>The use case, run in this memory as the employee the wish names sees it.</summary>
    public static IUseCase<TWish, TOutcome> ScopedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsEmployeeId,
        Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
    ) =>
        memory.ScopedUseCase(
            wishAsEmployeeId,
            (scopedMemory, _) => memoryAsUseCase(scopedMemory)
        );

    /// <summary>The use case, run in this memory as the employee the wish names sees it, and handed their scopes.</summary>
    public static IUseCase<TWish, TOutcome> ScopedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsEmployeeId,
        Func<IMemory, IScopes, IUseCase<TWish, TOutcome>> useCase
    ) =>
        new ScopedUseCase<TWish, TOutcome>(memory, wishAsEmployeeId, useCase);

    /// <summary>The use case, run once more where it answers StalePlan.</summary>
    public static IUseCase<TWish, TOutcome> ReplanningOnStale<TWish, TOutcome>(this IUseCase<TWish, TOutcome> useCase)
        where TOutcome : IOneOf =>
        new ReplanningUseCase<TWish, TOutcome>(useCase);
}
