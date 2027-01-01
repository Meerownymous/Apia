using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Scope;
using Apia.Query;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Employees;

namespace ResourcePlanning.UseCases;

/// <summary>Use case that runs with the scopes of the employee who makes the wish.</summary>
/// <remarks>If the teams of the employee change in the meantime, its commit is Stale.</remarks>
public sealed class ScopedUseCase<TWish, TOutcome>(
    IMemory memory,
    Func<TWish, Guid> wishAsEmployeeId,
    Func<IMemory, IScopes, IUseCase<TWish, TOutcome>> useCase
)
    : UseCaseEnvelope<TWish, TOutcome>(async wish =>
    {
        var branch = memory.NewBranch();
        var scopes = await ManagerOrEmployeeScopes(
            branch,
            wishAsEmployeeId(wish)
        );
        return await useCase(
            new AsMemory(
                memory.Recall(),
                new AsMemorizing(branch)
            ).Scoped(scopes),
            scopes
        ).Run(wish);
    })
{
    /// <summary>Use case that only needs the scoped memory.</summary>
    public ScopedUseCase(
        IMemory memory,
        Func<TWish, Guid> wishAsEmployeeId,
        Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
    )
        : this(memory, wishAsEmployeeId, (scopedMemory, _) => memoryAsUseCase(scopedMemory))
    {
    }

    private static async Task<IScopes> ManagerOrEmployeeScopes(IBranch branch, Guid employeeId)
    {
        var teams = await branch.Aggregate(new TeamsByManagerQuery(employeeId))
            .ToListAsync();
        return teams.Count > 0
            ? new ManagerScopes(teams)
            : ReadOnlyEmployeeScopes(employeeId);
    }

    private static IScopes ReadOnlyEmployeeScopes(Guid employeeId) =>
        new JoinedScopes(
            new ChangeForbiddingScopes(new OwnerScopes<Employee>(employee => employee.EmployeeId, employeeId)),
            new ChangeForbiddingScopes(new OwnerScopes<Allocation>(allocation => allocation.EmployeeId, employeeId))
        );
}

/// <summary>Methods that wrap a use case.</summary>
// Example: <c>memory.ScopedUseCase(wish => wish.ViewerId, scoped => new EmployeesByPeakLoad(scoped.Recall()))</c>.
public static partial class UseCaseSmarts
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
}
