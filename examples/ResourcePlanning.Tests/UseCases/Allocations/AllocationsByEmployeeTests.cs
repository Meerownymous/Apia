using Apia.Test.Shared.Seeding;
using ResourcePlanning.Tests.Backend;
using ResourcePlanning.Tests.Scenarios;
using ResourcePlanning.UseCases;
using ResourcePlanning.UseCases.Allocations.ByEmployee;
using ResourcePlanning.UseCases.Employees;
using Xunit;

namespace ResourcePlanning.Tests.UseCases.Allocations;

public sealed class AllocationsByEmployeeTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsTheEarliestAllocationFirst(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var monday = new DateOnly(2026, 3, 2);
        var wednesday = monday.AddDays(2);
        var friday = monday.AddDays(4);
        await new Seed<Employee>(
            ada,
            new BelongingAllocation(wednesday, friday, 20),
            new BelongingAllocation(friday, friday, 30),
            new BelongingAllocation(monday, friday, 10)
        )
            .Plant(memory);

        Assert.Equal(
            [monday, wednesday, friday],
            (
                await new AllocationsByEmployee(memory.Recall())
                    .Run(new(ada.EmployeeId, ada.EmployeeId))
            )
                .Select(allocation => allocation.FirstDay)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ShowsAnEmployeeTheirOwnAllocations(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var grace = new Employee(Guid.NewGuid(), "Grace");
        var managerId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new Scenario(
            new Seed<Employee>(
                ada,
                new BelongingAllocation(monday, friday, 60)
            ),
            new Seed<Employee>(
                grace,
                new BelongingTeam(managerId),
                new BelongingAllocation(monday, friday, 30)
            )
        )
            .Plant(memory);

        Assert.Equal(
            [60],
            (
                await memory.ScopedUseCase(
                    wish => wish.ViewerId,
                    scopedMemory => new AllocationsByEmployee(scopedMemory.Recall())
                )
                    .Run(new(ada.EmployeeId, ada.EmployeeId))
            )
                .Select(allocation => allocation.CapacityPercent)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_HidesTheAllocationsOfAColleague(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var grace = new Employee(Guid.NewGuid(), "Grace");
        var managerId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new Scenario(
            new Seed<Employee>(
                ada,
                new BelongingAllocation(monday, friday, 60)
            ),
            new Seed<Employee>(
                grace,
                new BelongingTeam(managerId),
                new BelongingAllocation(monday, friday, 30)
            )
        )
            .Plant(memory);

        Assert.Equal(
            [],
            (
                await memory.ScopedUseCase(
                    wish => wish.ViewerId,
                    scopedMemory => new AllocationsByEmployee(scopedMemory.Recall())
                )
                    .Run(new(ada.EmployeeId, grace.EmployeeId))
            )
                .Select(allocation => allocation.CapacityPercent)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ShowsAManagerTheAllocationsOfAnotherTeam(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var grace = new Employee(Guid.NewGuid(), "Grace");
        var managerId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new Scenario(
            new Seed<Employee>(
                ada,
                new BelongingAllocation(monday, friday, 60)
            ),
            new Seed<Employee>(
                grace,
                new BelongingTeam(managerId),
                new BelongingAllocation(monday, friday, 30)
            )
        )
            .Plant(memory);

        Assert.Equal(
            [60],
            (
                await memory.ScopedUseCase(
                    wish => wish.ViewerId,
                    scopedMemory => new AllocationsByEmployee(scopedMemory.Recall())
                )
                    .Run(new(managerId, ada.EmployeeId))
            )
                .Select(allocation => allocation.CapacityPercent)
        );
    }
}
