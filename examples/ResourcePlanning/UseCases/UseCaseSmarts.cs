using Apia.Memory;
using Apia.Memory.Scope;

namespace ResourcePlanning.UseCases;

/// <summary>Methods that wrap a use case.</summary>
// Example: <c>memory.ScopedUseCase(wish => wish.ViewerId, scoped => new EmployeesByPeakLoad(scoped.Recall()))</c>.
public static class UseCaseSmarts
{
    /// <summary>Use case, run in this memory with the scopes of the employee the wish names.</summary>
    public static IUseCase<TWish, TOutcome> ScopedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsEmployeeId,
        Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
    ) =>
        new ScopedUseCase<TWish, TOutcome>(memory, wishAsEmployeeId, memoryAsUseCase);

    /// <summary>Use case, run in this memory with the scopes of the employee the wish names.</summary>
    // The function gets these scopes too.
    public static IUseCase<TWish, TOutcome> ScopedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsEmployeeId,
        Func<IMemory, IScopes, IUseCase<TWish, TOutcome>> useCase
    ) =>
        new ScopedUseCase<TWish, TOutcome>(memory, wishAsEmployeeId, useCase);

    /// <summary>Use case, run a second time if its first outcome is outdated.</summary>
    public static IUseCase<TWish, TOutcome> RetryingWhen<TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase, Func<TOutcome, bool> outdated
    ) =>
        new RetryingWhen<TWish, TOutcome>(outdated, useCase);
}
