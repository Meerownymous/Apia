using Apia.Memory.Blueprint;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Employees;
using ResourcePlanning.UseCases.Projects;
using ResourcePlanning.UseCases.Teams;

namespace ResourcePlanning.Backend;

/// <summary>The employees, teams, projects and allocations of a department.</summary>
public sealed class DepartmentBlueprint() : BlueprintEnvelope(
    new EntityBlueprint<Employee>(employee => employee.EmployeeId),
    new EntityBlueprint<Team>(team => team.TeamId),
    new EntityBlueprint<Project>(project => project.ProjectId),
    new EntityBlueprint<Allocation>(allocation => allocation.AllocationId)
);
