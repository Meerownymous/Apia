using Apia;
using Apia.Memory.Branch;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Replycate;
using ResourcePlanning.Tests.Memory;
using ResourcePlanning.Tests.Scenarios;
using ResourcePlanning.UseCases;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Allocations.Creation;
using ResourcePlanning.UseCases.Allocations.Deletion;
using ResourcePlanning.UseCases.Employees;
using ResourcePlanning.UseCases.Projects;
using ResourcePlanning.UseCases.Teams;
using Xunit;

namespace ResourcePlanning.Tests.UseCases;

public sealed class RetryingWhenTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersOverbooked_WhenAnOverbookingAllocationArrivesMeanwhile(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new PlannableEmployee(ada, managerId, relaunch)
            .Plant(memory);
        var arrival = new Lazy<Task>(() =>
            new PlantableEntity<Employee>(
                ada,
                new BelongingAllocation(monday, friday, 80)
            ).Plant(memory)
        );

        Assert.IsType<Overbooked>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) =>
                        new AllocationCreation(
                            new CommitDelayingMemorizing(scopedMemory.Memorizing(), () => arrival.Value),
                            scopes
                        )
                ).RetryingWhen(outcome => outcome is { Value: Conflict })
                    .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, friday, 30))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_SavesTheAllocation_WhenAnAllocationWithRoomArrivesMeanwhile(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new PlannableEmployee(ada, managerId, relaunch)
            .Plant(memory);
        var arrival = new Lazy<Task>(() =>
            new PlantableEntity<Employee>(
                ada,
                new BelongingAllocation(monday, friday, 50)
            ).Plant(memory)
        );
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) =>
                new AllocationCreation(
                    new CommitDelayingMemorizing(scopedMemory.Memorizing(), () => arrival.Value),
                    scopes
                )
        ).RetryingWhen(outcome => outcome is { Value: Conflict })
            .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, friday, 30));

        Assert.Equal(
            [30, 50],
            await memory.Entities<Allocation>()
                .Matching(allocation => allocation.EmployeeId == ada.EmployeeId)
                .Select(allocation => allocation.CapacityPercent)
                .OrderBy(percent => percent)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNotInTeam_WhenTheEmployeeLeavesTheTeamMeanwhile(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        await new Scenario(
            new PlantableEntity<Project>(relaunch),
            new PlantableEntity<Employee>(
                ada,
                new BelongingTeam(teamId, managerId)
            )
        ).Plant(memory);
        var leaving = new Lazy<Task>(() =>
            new PlantableEntity<Team>(new Team(teamId, managerId, "Development", []))
                .Plant(memory)
        );

        Assert.IsType<NotInTeam>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) =>
                        new AllocationCreation(
                            new CommitDelayingMemorizing(scopedMemory.Memorizing(), () => leaving.Value),
                            scopes
                        )
                ).RetryingWhen(outcome => outcome is { Value: Conflict })
                    .Run(
                        new(
                            managerId,
                            ada.EmployeeId,
                            relaunch.ProjectId,
                            monday,
                            monday.AddDays(4),
                            30
                        )
                    )
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersConflict_WhenThePlanIsStaleTwice(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new PlannableEmployee(ada, managerId, relaunch)
            .Plant(memory);

        Assert.IsType<Conflict>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) =>
                        new AllocationCreation(
                            new CommitDelayingMemorizing(
                                scopedMemory.Memorizing(),
                                () =>
                                    new PlantableEntity<Employee>(
                                        ada,
                                        new BelongingAllocation(monday, friday, 10)
                                    ).Plant(memory)
                            ),
                            scopes
                        )
                ).RetryingWhen(outcome => outcome is { Value: Conflict })
                    .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, friday, 30))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_DeletesTheAllocation_WhenItChangesMeanwhile(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var allocationId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new PlantableEntity<Employee>(
            ada,
            new BelongingTeam(managerId),
            new BelongingAllocation(allocationId, monday, friday, 100)
        ).Plant(memory);
        var change = new Lazy<Task>(() =>
            new PlantableEntity<Employee>(
                ada,
                new BelongingAllocation(allocationId, monday, friday, 50)
            ).Plant(memory)
        );
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) =>
                new AllocationDeletion(
                    new CommitDelayingMemorizing(scopedMemory.Memorizing(), () => change.Value),
                    scopes
                )
        ).RetryingWhen(outcome => outcome is { Value: Conflict })
            .Run(new(managerId, allocationId));

        Assert.Empty(
            await memory.Entities<Allocation>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RefusesTheDeletion_WhenTheEmployeeLeavesTheTeamMeanwhile(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var managerId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var allocationId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new PlantableEntity<Employee>(
            new Employee(Guid.NewGuid(), "Ada"),
            new BelongingTeam(teamId, managerId),
            new BelongingAllocation(
                allocationId,
                monday,
                monday.AddDays(4),
                100
            )
        ).Plant(memory);
        var leaving = new Lazy<Task>(() =>
            new PlantableEntity<Team>(new Team(teamId, managerId, "Development", []))
                .Plant(memory)
        );

        Assert.IsType<NoSuchAllocation>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) =>
                        new AllocationDeletion(
                            new CommitDelayingMemorizing(scopedMemory.Memorizing(), () => leaving.Value),
                            scopes
                        )
                ).RetryingWhen(outcome => outcome is { Value: Conflict })
                    .Run(new(managerId, allocationId))
            ).Value
        );
    }
}
