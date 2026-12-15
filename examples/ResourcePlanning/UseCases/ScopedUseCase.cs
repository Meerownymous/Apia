using Apia;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Scope;
using Apia.Query;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Employees;

namespace ResourcePlanning.UseCases;

/// <summary>A use case that runs in the memory of the employee who wishes it, scoped to what they may see and change.</summary>
/// <remarks>Its commit is Stale where the teams of the employee change meanwhile.</remarks>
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
            new ScopedMemory(
                new AsMemory(
                    memory.Recall(),
                    new AsMemorizing(branch)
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
        var teams = await branch.Recall()
            .Aggregate(
                new TeamsByManagerQuery(employeeId)
            ).ToListAsync();
        return teams.Count > 0
            ? new EmptyScopes()
                .With(
                    new ManagerScope(teams)
                )
            : OwnAllocationScopes(employeeId);
    }

    /// <summary>Scopes that show the employee, their allocations and every team and project, and forbid every change.</summary>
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
