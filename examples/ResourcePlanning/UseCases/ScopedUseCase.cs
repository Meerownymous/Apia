using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Scope;
using Apia.Query;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Employees;

namespace ResourcePlanning.UseCases;

/// <summary>
/// A use case that runs in the memory of the employee who wishes it: a manager sees the whole department and changes
/// the allocations of their teams, and everyone else sees their own allocations and changes none.
/// </summary>
/// <remarks>It runs on one branch, whose commit is Stale where the teams of the employee change meanwhile.</remarks>
public sealed class ScopedUseCase<TWish, TOutcome>(
    IMemory memory,
    Func<TWish, Guid> wishAsEmployeeId,
    Func<IMemory, IScopes, IUseCase<TWish, TOutcome>> useCase
)
    : UseCaseEnvelope<TWish, TOutcome>(async wish =>
    {
        var branch = memory.Branches()
            .Branch();
        var scopes = await EmployeeScopes(
            branch,
            wishAsEmployeeId(wish)
        );
        return await useCase(
            new ScopedMemory(
                new AsMemory(
                    memory.Recall(),
                    new AsBranches(branch)
                ),
                new EmptyWarps(),
                scopes
            ),
            scopes
        ).Run(wish);
    })
{
    /// <summary>The scopes of the employee, which are a manager's where a team is theirs.</summary>
    private static async Task<IScopes> EmployeeScopes(IBranch branch, Guid employeeId)
    {
        // Asked of the branch the use case commits, which protects the answer.
        var teams = await branch.Aggregate(
            new TeamsByManagerQuery(employeeId)
        ).ToListAsync();
        return teams.Count > 0
            ? new EmptyScopes()
                .With(
                    new ManagerScope(teams)
                )
            : OwnAllocationScopes(employeeId);
    }

    /// <summary>The employee and their allocations, apart from teams and projects the only ones visible, and nothing changeable.</summary>
    private static IScopes OwnAllocationScopes(Guid employeeId) =>
        new EmptyScopes()
            .With(
                new ChangeForbiddingScope<Employee>(
                    new OwnerScope<Employee>(employee => employee.EmployeeId, employeeId)
                )
            ).With(
                new ChangeForbiddingScope<Allocation>(
                    new OwnerScope<Allocation>(allocation => allocation.EmployeeId, employeeId)
                )
            );
}
