using Apia.Memory.Entities;
using Apia.Memory.Scope;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Teams;

namespace ResourcePlanning.UseCases;

/// <summary>The scopes of a manager: every allocation visible, those of the given teams' members changeable.</summary>
public sealed class ManagerScopes(IReadOnlyCollection<Team> teams) : ScopesEnvelope(
    new EntityScopes<Allocation>(
        _ => true,
        allocation => Covers(teams, allocation),
        allocation => Covers(teams, allocation),
        () =>
            new AlwaysTrue<Allocation>()
                .Statement()
    )
)
{
    /// <summary>Whether the allocation is one of a member of the teams.</summary>
    private static bool Covers(IReadOnlyCollection<Team> teams, Allocation allocation) =>
        teams.Any(team => team.MemberIds.Contains(allocation.EmployeeId));
}
