using Apia.Memory;
using Apia.Memory.Scope;
using OneOf;

namespace ResourcePlanning.UseCases;

/// <summary>Methods that wrap a use case, so that its wish and outcome need not be written.</summary>
// Example: <c>memory.ScopedUseCase(wish => wish.ViewerId, scoped => new EmployeesByPeakLoad(scoped.Recall()))</c>.
public static class UseCaseSmarts
{
    /// <summary>The use case, run in this memory with the scopes of the employee that the wish names.</summary>
    public static IUseCase<TWish, TOutcome> ScopedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsEmployeeId,
        Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
    ) =>
        memory.ScopedUseCase(
            wishAsEmployeeId,
            (scopedMemory, _) => memoryAsUseCase(scopedMemory)
        );

    /// <summary>The use case, run in this memory with the scopes of the employee that the wish names.</summary>
    // The function gets these scopes too.
    public static IUseCase<TWish, TOutcome> ScopedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsEmployeeId,
        Func<IMemory, IScopes, IUseCase<TWish, TOutcome>> useCase
    ) =>
        new ScopedUseCase<TWish, TOutcome>(memory, wishAsEmployeeId, useCase);

    /// <summary>The use case, run a second time if its outcome is StalePlan.</summary>
    public static IUseCase<TWish, TOutcome> RetryingOnStale<TWish, TOutcome>(this IUseCase<TWish, TOutcome> useCase)
        where TOutcome : IOneOf =>
        new RetryingUseCase<TWish, TOutcome>(useCase);
}
