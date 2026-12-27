using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Scope;
using Apia.Query;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Employees;

namespace ResourcePlanning.UseCases;

/// <summary>Use case that runs with the scopes of the employee who wishes it.</summary>
/// <remarks>If the teams of the employee change in the meantime, its commit is Stale.</remarks>
public sealed class ScopedUseCase<TWish, TOutcome>(
    IMemory memory,
    Func<TWish, Guid> wishAsEmployeeId,
    Func<IMemory, IScopes, IUseCase<TWish, TOutcome>> useCase
)
    : UseCaseEnvelope<TWish, TOutcome>(async wish =>
    {
        var branch = memory.NewBranch();
        var scopes = await EmployeeScopes(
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
    /// <summary>Use case made of the scoped memory alone.</summary>
    public ScopedUseCase(
        IMemory memory,
        Func<TWish, Guid> wishAsEmployeeId,
        Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
    )
        : this(memory, wishAsEmployeeId, (scopedMemory, _) => memoryAsUseCase(scopedMemory))
    {
    }

    /// <summary>Scopes of a manager if the employee has a team, otherwise those of an employee.</summary>
    private static async Task<IScopes> EmployeeScopes(IBranch branch, Guid employeeId)
    {
        // The same branch reads the teams and commits the use case, so a change of the teams makes the commit Stale.
        var teams = await branch.Aggregate(new TeamsByManagerQuery(employeeId))
            .ToListAsync();
        return teams.Count > 0
            ? new ManagerScopes(teams)
            : OwnAllocationScopes(employeeId);
    }

    /// <summary>
    /// Scopes that show an employee their own allocations and every team and project, and allow no change.
    /// </summary>
    private static IScopes OwnAllocationScopes(Guid employeeId) =>
        new JoinedScopes(
            new ChangeForbiddingScopes(new OwnerScopes<Employee>(employee => employee.EmployeeId, employeeId)),
            new ChangeForbiddingScopes(new OwnerScopes<Allocation>(allocation => allocation.EmployeeId, employeeId))
        );
}
