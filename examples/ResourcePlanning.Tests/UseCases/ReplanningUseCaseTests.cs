using Apia;
using Apia.Test.Shared.Seeding;
using ResourcePlanning.Tests.Backend;
using ResourcePlanning.Tests.Branches;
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

public sealed class ReplanningUseCaseTests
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
        // Lazy, so that the allocation arrives ahead of the first commit alone.
        var arrival = new Lazy<Task>(() =>
            new Seed<Employee>(
                ada,
                new BelongingAllocation(monday, friday, 80)
            )
                .Plant(memory)
        );

        Assert.IsType<Overbooked>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) =>
                        new AllocationCreation(
                            new CommitDelayingBranches(scopedMemory.Branches(), () => arrival.Value),
                            scopes
                        )
                )
                    .ReplanningOnStale()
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
        // Lazy, so that the allocation arrives ahead of the first commit alone.
        var arrival = new Lazy<Task>(() =>
            new Seed<Employee>(
                ada,
                new BelongingAllocation(monday, friday, 50)
            )
                .Plant(memory)
        );
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) =>
                new AllocationCreation(
                    new CommitDelayingBranches(scopedMemory.Branches(), () => arrival.Value),
                    scopes
                )
        )
            .ReplanningOnStale()
            .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, friday, 30));

        Assert.Equal(
            [30, 50],
            await memory.Matching<Allocation>(allocation => allocation.EmployeeId == ada.EmployeeId)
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
            new Seed<Project>(relaunch),
            new Seed<Employee>(
                ada,
                new BelongingTeam(teamId, managerId)
            )
        )
            .Plant(memory);
        // Lazy, so that the employee leaves ahead of the first commit alone.
        var leaving = new Lazy<Task>(() =>
            new Seed<Team>(
                new Team(teamId, managerId, "Development", [])
            )
                .Plant(memory)
        );

        Assert.IsType<NotInTeam>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) =>
                        new AllocationCreation(
                            new CommitDelayingBranches(scopedMemory.Branches(), () => leaving.Value),
                            scopes
                        )
                )
                    .ReplanningOnStale()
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
    public async Task Run_AnswersStalePlan_WhenThePlanIsStaleTwice(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new PlannableEmployee(ada, managerId, relaunch)
            .Plant(memory);

        Assert.IsType<StalePlan>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) =>
                        new AllocationCreation(
                            new CommitDelayingBranches(
                                scopedMemory.Branches(),
                                () =>
                                    new Seed<Employee>(
                                        ada,
                                        new BelongingAllocation(monday, friday, 10)
                                    )
                                        .Plant(memory)
                            ),
                            scopes
                        )
                )
                    .ReplanningOnStale()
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
        await new Seed<Employee>(
            ada,
            new BelongingTeam(managerId),
            new BelongingAllocation(allocationId, monday, friday, 100)
        )
            .Plant(memory);
        // Lazy, so that the allocation changes ahead of the first commit alone.
        var change = new Lazy<Task>(() =>
            new Seed<Employee>(
                ada,
                new BelongingAllocation(allocationId, monday, friday, 50)
            )
                .Plant(memory)
        );
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) =>
                new AllocationDeletion(
                    new CommitDelayingBranches(scopedMemory.Branches(), () => change.Value),
                    scopes
                )
        )
            .ReplanningOnStale()
            .Run(new(managerId, allocationId));

        Assert.Empty(
            await memory.All<Allocation>()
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
        await new Seed<Employee>(
            new Employee(Guid.NewGuid(), "Ada"),
            new BelongingTeam(teamId, managerId),
            new BelongingAllocation(
                allocationId,
                monday,
                monday.AddDays(4),
                100
            )
        )
            .Plant(memory);
        // Lazy, so that the employee leaves ahead of the first commit alone.
        var leaving = new Lazy<Task>(() =>
            new Seed<Team>(
                new Team(teamId, managerId, "Development", [])
            )
                .Plant(memory)
        );

        Assert.IsType<NotInTeam>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) =>
                        new AllocationDeletion(
                            new CommitDelayingBranches(scopedMemory.Branches(), () => leaving.Value),
                            scopes
                        )
                )
                    .ReplanningOnStale()
                    .Run(new(managerId, allocationId))
            ).Value
        );
    }
}
