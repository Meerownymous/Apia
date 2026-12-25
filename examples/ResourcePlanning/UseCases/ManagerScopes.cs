using Apia.Memory.Scope;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Teams;

namespace ResourcePlanning.UseCases;

/// <summary>The scopes of a manager, who sees every allocation but changes only those of their own teams.</summary>
public sealed class ManagerScopes(IReadOnlyCollection<Team> teams) : ScopesEnvelope(
    new EntityScopes<Allocation>(
        _ => true,
        allocation => Covers(teams, allocation),
        allocation => Covers(teams, allocation),
        () => new AllIncluded(typeof(Allocation))
    )
)
{
    /// <summary>Whether the allocation is for a member of one of these teams.</summary>
    private static bool Covers(IReadOnlyCollection<Team> teams, Allocation allocation) =>
        teams.Any(team => team.MemberIds.Contains(allocation.EmployeeId));
}
