using Apia.Memory.Scope;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Teams;

namespace ResourcePlanning.UseCases;

/// <summary>Scopes of a manager, who sees every allocation but can only change those of their own teams.</summary>
public sealed class ManagerScopes(IReadOnlyCollection<Team> teams) : ScopesEnvelope(
    new EntityScopes<Allocation>(
        _ => true,
        allocation => IsForTeamMember(teams, allocation),
        allocation => IsForTeamMember(teams, allocation),
        () => new AllIncluded(typeof(Allocation))
    )
)
{
    private static bool IsForTeamMember(IReadOnlyCollection<Team> teams, Allocation allocation) =>
        teams.Any(team => team.MemberIds.Contains(allocation.EmployeeId));
}
