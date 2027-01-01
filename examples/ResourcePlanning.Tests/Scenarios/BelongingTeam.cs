using Apia.Test.Shared.Planting;
using ResourcePlanning.UseCases.Employees;
using ResourcePlanning.UseCases.Teams;

namespace ResourcePlanning.Tests.Scenarios;

/// <summary>Team of the given manager, whose only member is the employee it belongs to.</summary>
public sealed class BelongingTeam(Guid teamId, Guid managerId)
    : BelongingEnvelope<Employee>(employee =>
        new PlantableEntity<Team>(new Team(teamId, managerId, "Development", [employee.EmployeeId]))
    )
{
    /// <summary>Team with a new id.</summary>
    public BelongingTeam(Guid managerId) : this(Guid.NewGuid(), managerId) { }
}
