using Apia;
using Apia.Memory;
using Apia.Test.Shared.Seeding;
using ResourcePlanning.Tests.Backend;
using ResourcePlanning.Tests.Branches;
using ResourcePlanning.Tests.Scenarios;
using ResourcePlanning.UseCases;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Allocations.Creation;
using ResourcePlanning.UseCases.Employees;
using ResourcePlanning.UseCases.Projects;
using Xunit;

namespace ResourcePlanning.Tests.UseCases.Allocations;

/// <summary>
/// Plans made at one instant: of those for one employee's last capacity one comes true, and those for different
/// employees all do.
/// </summary>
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
            )
                .Plant(memory);
            plannedCounts.Add(
                await PlannedCount(
                    memory,
                    managerIds.Select(managerId => RacingWish(managerId, ada, relaunch))
                        .ToList()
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
                    )
                    .ToArray<IPlantable>()
            )
                .Plant(memory);
            plannedCounts.Add(
                await PlannedCount(
                    memory,
                    employees.Select(employee => RacingWish(managerId, employee, relaunch))
                        .ToList()
                )
            );
        }

        Assert.Equal(new[] { 8 }, plannedCounts.Distinct());
    }

    /// <summary>The wish for more than half of what the employee can take.</summary>
    private static AllocationCreation.Wish RacingWish(Guid managerId, Employee employee, Project project)
    {
        var monday = new DateOnly(2026, 3, 2);
        return new AllocationCreation.Wish(
            managerId,
            employee.EmployeeId,
            project.ProjectId,
            monday,
            monday.AddDays(4),
            60
        );
    }

    /// <summary>How many of the wishes came true, all of them decided before the first one commits.</summary>
    private static async Task<int> PlannedCount(IMemory memory, IReadOnlyCollection<AllocationCreation.Wish> wishes)
    {
        using var decisions = new CountdownEvent(wishes.Count);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        // Held in a variable: every wish has to be on its way before the gate opens.
        var racingUseCases = wishes
            .Select(wish => Task.Run(() => ComesTrue(
                memory,
                wish,
                async () =>
                {
                    decisions.Signal();
                    await release.Task;
                }
            )))
            .ToList();
        // Every wish is decided before the gate opens.
        var decided = await Task.Run(() =>
            decisions.Wait(
                TimeSpan.FromSeconds(30)
            )
        );
        release.SetResult();
        return decided
            ? (
                await Task.WhenAll(racingUseCases)
            )
                .Count(cameTrue => cameTrue)
            : throw new TimeoutException("A racing wish was refused before its commit.");
    }

    /// <summary>Whether the wish comes true, its commit delayed by the given work.</summary>
    private static async Task<bool> ComesTrue(IMemory memory, AllocationCreation.Wish wish, Func<Task> workAhead) =>
        (
            await memory.ScopedUseCase(
                given => given.ManagerId,
                (scopedMemory, scopes) =>
                    new AllocationCreation(
                        new CommitDelayingBranches(
                            scopedMemory.Branches(),
                            workAhead
                        ),
                        scopes
                    )
            )
                .Run(wish)
        )
            .Match(_ => true, _ => false, _ => false, _ => false, _ => false, _ => false);
}
