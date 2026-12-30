using Apia.Memory;
using Apia.Memory.Scope;

namespace ResourcePlanning.UseCases;

/// <summary>Methods that wrap a use case.</summary>
// Example: <c>memory.ScopedUseCase(wish => wish.ViewerId, scoped => new EmployeesByPeakLoad(scoped.Recall()))</c>.
public static class UseCaseSmarts
{
    /// <summary>Use case that runs in this memory with the scopes of the employee named in the wish.</summary>
    public static IUseCase<TWish, TOutcome> ScopedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsEmployeeId,
        Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
    ) =>
        new ScopedUseCase<TWish, TOutcome>(memory, wishAsEmployeeId, memoryAsUseCase);

    /// <summary>Use case that runs in this memory with the scopes of the employee named in the wish.</summary>
    // The function also gets these scopes.
    public static IUseCase<TWish, TOutcome> ScopedUseCase<TWish, TOutcome>(
        this IMemory memory,
        Func<TWish, Guid> wishAsEmployeeId,
        Func<IMemory, IScopes, IUseCase<TWish, TOutcome>> useCase
    ) =>
        new ScopedUseCase<TWish, TOutcome>(memory, wishAsEmployeeId, useCase);

    /// <summary>Use case that runs a second time if its first outcome is outdated.</summary>
    public static IUseCase<TWish, TOutcome> RetryingWhen<TWish, TOutcome>(
        this IUseCase<TWish, TOutcome> useCase, Func<TOutcome, bool> outdated
    ) =>
        new RetryingWhen<TWish, TOutcome>(outdated, useCase);
}
