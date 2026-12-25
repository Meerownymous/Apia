using Apia.Memory.Blueprint;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Employees;
using ResourcePlanning.UseCases.Projects;
using ResourcePlanning.UseCases.Teams;

namespace ResourcePlanning.Memory;

/// <summary>The blueprint of a department, with its employees, teams, projects and allocations.</summary>
public sealed class DepartmentBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<Employee>(employee => employee.EmployeeId),
    new EntityBlueprint<Team>(team => team.TeamId),
    new EntityBlueprint<Project>(project => project.ProjectId),
    new EntityBlueprint<Allocation>(allocation => allocation.AllocationId)
);
