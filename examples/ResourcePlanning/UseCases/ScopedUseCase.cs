using Apia;
using Apia.Memory;
using Apia.Memory.Scope;
using Apia.Query;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Employees;
using ResourcePlanning.UseCases.Projects;
using ResourcePlanning.UseCases.Teams;
using ResourcePlanning.UseCases.Teams.SharedQueries;

namespace ResourcePlanning.UseCases;

/// <summary>
/// A use case that runs in the memory of the employee who wishes it: a manager sees the whole department and changes
/// the allocations of their teams, and everyone else sees their own allocations and changes none.
/// </summary>
public sealed class ScopedUseCase<TWish, TOutcome>(
    IMemory memory,
    Func<TWish, Guid> wishAsEmployeeId,
    Func<IMemory, IUseCase<TWish, TOutcome>> memoryAsUseCase
)
    : UseCaseEnvelope<TWish, TOutcome>(async wish =>
    {
        var employeeId = wishAsEmployeeId(wish);
        var teams = await memory.Aggregate(
            new TeamsByManagerQuery(employeeId)
        )
            .ToListAsync();
        var scopes = teams.Count > 0
            ? ManagerScopes(teams)
            : EmployeeScopes(employeeId);
        return await memoryAsUseCase(
            new ScopedMemory(
                memory,
                new EmptyWarps(),
                scopes
            )
        )
            .Run(wish);
    })
{
    /// <summary>The whole department visible, the allocations of the teams changeable.</summary>
    private static IScopes ManagerScopes(IReadOnlyCollection<Team> teams) =>
        TeamAndProjectScopes()
            .With(new ChangeForbiddingScope<Employee>())
            .With(
                new ManagerScope(teams)
            );

    /// <summary>The employee and their allocations visible, and nothing changeable.</summary>
    private static IScopes EmployeeScopes(Guid employeeId) =>
        TeamAndProjectScopes()
            .With(
                new EmployeeScope<Employee>(employee => employee.EmployeeId, employeeId)
            )
            .With(
                new EmployeeScope<Allocation>(allocation => allocation.EmployeeId, employeeId)
            );

    /// <summary>Teams and projects, visible for everyone and changeable for nobody.</summary>
    private static IScopes TeamAndProjectScopes() =>
        new EmptyScopes()
            .With(new ChangeForbiddingScope<Team>())
            .With(new ChangeForbiddingScope<Project>());
}
