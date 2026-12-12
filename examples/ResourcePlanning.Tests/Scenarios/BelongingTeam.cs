using Apia.Test.Shared.Seeding;
using ResourcePlanning.UseCases.Employees;
using ResourcePlanning.UseCases.Teams;

namespace ResourcePlanning.Tests.Scenarios;

/// <summary>A team of the given manager, whose one member is the employee it belongs to.</summary>
public sealed class BelongingTeam(Guid teamId, Guid managerId)
    : BelongingEnvelope<Employee>(employee =>
        new Seed<Team>(
            new Team(teamId, managerId, "Development", [employee.EmployeeId])
        )
    )
{
    /// <summary>A team of the given manager under an id of its own.</summary>
    public BelongingTeam(Guid managerId) : this(Guid.NewGuid(), managerId) { }
}
