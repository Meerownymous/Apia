using Apia;
using Apia.Test.Shared.Seeding;
using ResourcePlanning.Tests.Backend;
using ResourcePlanning.Tests.Branches;
using ResourcePlanning.Tests.Scenarios;
using ResourcePlanning.UseCases;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Allocations.Deletion;
using ResourcePlanning.UseCases.Employees;
using ResourcePlanning.UseCases.Teams;
using Xunit;

namespace ResourcePlanning.Tests.UseCases.Allocations;

public sealed class AllocationDeletionTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesTheAllocation(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var managerId = Guid.NewGuid();
        var allocationId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new Seed<Employee>(
            new Employee(Guid.NewGuid(), "Ada"),
            new BelongingTeam(managerId),
            new BelongingAllocation(
                allocationId,
                monday,
                monday.AddDays(4),
                100
            )
        )
            .Plant(memory);
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) => new AllocationDeletion(scopedMemory.Branches(), scopes)
        )
            .Run(new(managerId, allocationId));

        Assert.Empty(
            await memory.All<Allocation>()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesTheAllocation_AsTheManagerSeesTheDepartment(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var managerId = Guid.NewGuid();
        var allocationId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new Seed<Employee>(
            new Employee(Guid.NewGuid(), "Ada"),
            new BelongingTeam(managerId),
            new BelongingAllocation(
                allocationId,
                monday,
                monday.AddDays(4),
                100
            )
        )
            .Plant(memory);
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) => new AllocationDeletion(scopedMemory.Branches(), scopes)
        )
            .Run(new(managerId, allocationId));

        Assert.Empty(
            await memory.All<Allocation>()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchAllocation_WhenTheAllocationIsUnknown(IFreshMemories memories)
    {
        Assert.IsType<NoSuchAllocation>(
            (
                await memories.Memory()
                    .ScopedUseCase(
                        wish => wish.ManagerId,
                        (scopedMemory, scopes) => new AllocationDeletion(scopedMemory.Branches(), scopes)
                    )
                    .Run(new(Guid.NewGuid(), Guid.NewGuid()))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNotInTeam_WhenTheEmployeeIsInTheTeamOfAnotherManager(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var managerId = Guid.NewGuid();
        var allocationId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new Scenario(
            new Seed<Employee>(
                new Employee(Guid.NewGuid(), "Ada"),
                new BelongingTeam(Guid.NewGuid()),
                new BelongingAllocation(
                    allocationId,
                    monday,
                    monday.AddDays(4),
                    100
                )
            ),
            new Seed<Employee>(
                new Employee(Guid.NewGuid(), "Grace"),
                new BelongingTeam(managerId)
            )
        )
            .Plant(memory);

        Assert.IsType<NotInTeam>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationDeletion(scopedMemory.Branches(), scopes)
                )
                    .Run(new(managerId, allocationId))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheAllocation_WhenTheEmployeeIsInTheTeamOfAnotherManager(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var managerId = Guid.NewGuid();
        var allocationId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new Scenario(
            new Seed<Employee>(
                new Employee(Guid.NewGuid(), "Ada"),
                new BelongingTeam(Guid.NewGuid()),
                new BelongingAllocation(
                    allocationId,
                    monday,
                    monday.AddDays(4),
                    100
                )
            ),
            new Seed<Employee>(
                new Employee(Guid.NewGuid(), "Grace"),
                new BelongingTeam(managerId)
            )
        )
            .Plant(memory);
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) => new AllocationDeletion(scopedMemory.Branches(), scopes)
        )
            .Run(new(managerId, allocationId));

        Assert.Single(
            await memory.All<Allocation>()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersStalePlan_WhenTheAllocationChangesMeanwhile(IFreshMemories memories)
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

        Assert.IsType<StalePlan>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) =>
                        new AllocationDeletion(
                            new CommitDelayingBranches(
                                scopedMemory.Branches(),
                                () =>
                                    new Seed<Employee>(
                                        ada,
                                        new BelongingAllocation(allocationId, monday, friday, 50)
                                    )
                                        .Plant(memory)
                            ),
                            scopes
                        )
                )
                    .Run(new(managerId, allocationId))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_KeepsTheAllocationAsChanged_WhenThePlanIsStale(IFreshMemories memories)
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
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) =>
                new AllocationDeletion(
                    new CommitDelayingBranches(
                        scopedMemory.Branches(),
                        () =>
                            new Seed<Employee>(
                                ada,
                                new BelongingAllocation(allocationId, monday, friday, 50)
                            )
                                .Plant(memory)
                    ),
                    scopes
                )
        )
            .Run(new(managerId, allocationId));

        Assert.Equal(
            [50],
            await memory.Matching<Allocation>(allocation => allocation.EmployeeId == ada.EmployeeId)
                .Select(allocation => allocation.CapacityPercent)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersStalePlan_WhenTheEmployeeLeavesTheTeamMeanwhile(IFreshMemories memories)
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

        Assert.IsType<StalePlan>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) =>
                        new AllocationDeletion(
                            new CommitDelayingBranches(
                                scopedMemory.Branches(),
                                () =>
                                    new Seed<Team>(
                                        new Team(teamId, managerId, "Development", [])
                                    )
                                        .Plant(memory)
                            ),
                            scopes
                        )
                )
                    .Run(new(managerId, allocationId))
            ).Value
        );
    }
}
