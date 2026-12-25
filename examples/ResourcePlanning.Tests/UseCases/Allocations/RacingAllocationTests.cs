using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Seeding;
using ResourcePlanning.Tests.Memory;
using ResourcePlanning.Tests.Scenarios;
using ResourcePlanning.UseCases.Allocations.Creation;
using ResourcePlanning.UseCases.Employees;
using ResourcePlanning.UseCases.Projects;
using Xunit;

namespace ResourcePlanning.Tests.UseCases.Allocations;

/// <summary>Tests of several plans that are made at the same moment.</summary>
// If they want the last capacity of one employee, one comes true. For different employees, all do.
public sealed class RacingAllocationTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PlansOnce_WhenManagersRaceForTheLastCapacityOfOneEmployee(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        await new Seed<Project>(relaunch)
            .Plant(memory);
        var plannedCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var ada = new Employee(Guid.NewGuid(), $"Ada {round}");
            var managerIds = Enumerable.Range(0, 8)
                .Select(_ => Guid.NewGuid())
                .ToList();
            await new Seed<Employee>(
                ada,
                managerIds.Select(managerId => new BelongingTeam(managerId))
                    .ToArray<IBelonging<Employee>>()
            ).Plant(memory);
            plannedCounts.Add(
                await new RacingAllocation(memory)
                    .Run(
                        managerIds
                            .Select(managerId =>
                                new AllocationCreation.Wish(
                                    managerId,
                                    ada.EmployeeId,
                                    relaunch.ProjectId,
                                    new DateOnly(2026, 3, 2),
                                    new DateOnly(2026, 3, 6),
                                    60
                                )
                            ).ToList()
                    )
            );
        }

        Assert.Equal(new[] { 1 }, plannedCounts.Distinct());
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PlansEveryEmployee_WhenOneManagerRacesForEachOfThem(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        await new Seed<Project>(relaunch)
            .Plant(memory);
        var plannedCounts = new List<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var managerId = Guid.NewGuid();
            var employees = Enumerable.Range(0, 8)
                .Select(number => new Employee(Guid.NewGuid(), $"Employee {number} of round {round}"))
                .ToList();
            await new Scenario(
                employees
                    .Select(employee =>
                        new Seed<Employee>(
                            employee,
                            new BelongingTeam(managerId)
                        )
                    ).ToArray<IPlantable>()
            ).Plant(memory);
            plannedCounts.Add(
                await new RacingAllocation(memory)
                    .Run(
                        employees
                            .Select(employee =>
                                new AllocationCreation.Wish(
                                    managerId,
                                    employee.EmployeeId,
                                    relaunch.ProjectId,
                                    new DateOnly(2026, 3, 2),
                                    new DateOnly(2026, 3, 6),
                                    60
                                )
                            ).ToList()
                    )
            );
        }

        Assert.Equal(new[] { 8 }, plannedCounts.Distinct());
    }
}
