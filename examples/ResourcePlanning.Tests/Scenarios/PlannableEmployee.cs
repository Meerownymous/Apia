using Apia.Test.Shared.Planting;
using ResourcePlanning.UseCases.Employees;
using ResourcePlanning.UseCases.Projects;

namespace ResourcePlanning.Tests.Scenarios;

/// <summary>Employee in a team of the given manager, along with a project.</summary>
public sealed class PlannableEmployee(
    Employee employee, Guid managerId, Project project, params IBelonging<Employee>[] belongings
)
    : PlantableEnvelope(() =>
        new Scenario(
            new PlantableEntity<Project>(project),
            new PlantableEntity<Employee>(
                employee,
                belongings.Prepend(new BelongingTeam(managerId))
                    .ToArray()
            )
        )
    );
