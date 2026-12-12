using Apia.Test.Shared.Seeding;
using ResourcePlanning.UseCases.Employees;
using ResourcePlanning.UseCases.Projects;

namespace ResourcePlanning.Tests.Scenarios;

/// <summary>The given employee in a team of the given manager, and the given project to plan them onto.</summary>
public sealed class PlannableEmployee(
    Employee employee, Guid managerId, Project project, params IBelonging<Employee>[] belongings
)
    : PlantableEnvelope(() =>
        new Scenario(
            new Seed<Project>(project),
            new Seed<Employee>(
                employee,
                belongings.Prepend(
                    new BelongingTeam(managerId)
                )
                    .ToArray()
            )
        )
    );
