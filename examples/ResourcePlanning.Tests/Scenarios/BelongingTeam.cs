using Apia.Test.Shared.Seeding;
using ResourcePlanning.UseCases.Employees;
using ResourcePlanning.UseCases.Teams;

namespace ResourcePlanning.Tests.Scenarios;

/// <summary>A team of the given manager, with the employee it belongs to as its only member.</summary>
public sealed class BelongingTeam(Guid teamId, Guid managerId)
    : BelongingEnvelope<Employee>(employee =>
        new Seed<Team>(
            new Team(teamId, managerId, "Development", [employee.EmployeeId])
        )
    )
{
    /// <summary>A team of the given manager with a new id.</summary>
    public BelongingTeam(Guid managerId) : this(Guid.NewGuid(), managerId) { }
}
