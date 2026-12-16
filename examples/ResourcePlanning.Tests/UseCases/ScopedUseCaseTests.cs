using Apia;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Seeding;
using ResourcePlanning.Tests.Backend;
using ResourcePlanning.Tests.Scenarios;
using ResourcePlanning.UseCases;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Allocations.SharedQueries;
using ResourcePlanning.UseCases.Employees;
using ResourcePlanning.UseCases.Employees.ByPeakLoad;
using ResourcePlanning.UseCases.Teams;
using Xunit;

namespace ResourcePlanning.Tests.UseCases;

public sealed class ScopedUseCaseTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RefusesAManagerToPlanAnotherTeam(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var managerId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new Seed<Employee>(
            new Employee(Guid.NewGuid(), "Ada"),
            new BelongingTeam(managerId)
        ).Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await memory.ScopedUseCase<Allocation, bool>(
                    _ => managerId,
                    scopedMemory =>
                        new AsUseCase<Allocation, bool>(async given =>
                        {
                            await scopedMemory.NewBranch()
                                .Save(given);
                            return true;
                        })
                ).Run(
                    new Allocation(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), monday, monday, 100)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RefusesAnEmployeeToPlanThemself(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var monday = new DateOnly(2026, 3, 2);
        await new Seed<Employee>(
            ada,
            new BelongingTeam(Guid.NewGuid())
        ).Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await memory.ScopedUseCase<Allocation, bool>(
                    _ => ada.EmployeeId,
                    scopedMemory =>
                        new AsUseCase<Allocation, bool>(async given =>
                        {
                            await scopedMemory.NewBranch()
                                .Save(given);
                            return true;
                        })
                ).Run(
                    new Allocation(Guid.NewGuid(), ada.EmployeeId, Guid.NewGuid(), monday, monday, 100)
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RefusesAManagerToExtendTheirTeam(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var managerId = Guid.NewGuid();
        await new Seed<Employee>(
            new Employee(Guid.NewGuid(), "Ada"),
            new BelongingTeam(managerId)
        ).Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await memory.ScopedUseCase<Team, bool>(
                    _ => managerId,
                    scopedMemory =>
                        new AsUseCase<Team, bool>(async given =>
                        {
                            await scopedMemory.NewBranch()
                                .Save(given);
                            return true;
                        })
                ).Run(
                    new Team(Guid.NewGuid(), managerId, "Development", [Guid.NewGuid()])
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RefusesAnEmployeeToBecomeAManager(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        await new Seed<Employee>(
            ada,
            new BelongingTeam(Guid.NewGuid())
        ).Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await memory.ScopedUseCase<Team, bool>(
                    _ => ada.EmployeeId,
                    scopedMemory =>
                        new AsUseCase<Team, bool>(async given =>
                        {
                            await scopedMemory.NewBranch()
                                .Save(given);
                            return true;
                        })
                ).Run(
                    new Team(Guid.NewGuid(), ada.EmployeeId, "Development", [ada.EmployeeId])
                )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RefusesAManagerToDeleteAnAllocationOfAnotherTeam(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var otherManagerId = Guid.NewGuid();
        var allocationId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new Scenario(
            new Seed<Employee>(
                new Employee(Guid.NewGuid(), "Ada"),
                new BelongingTeam(Guid.NewGuid()),
                new BelongingAllocation(allocationId, monday, monday, 100)
            ),
            new Seed<Employee>(
                new Employee(Guid.NewGuid(), "Grace"),
                new BelongingTeam(otherManagerId)
            )
        ).Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await memory.ScopedUseCase<Guid, bool>(
                    _ => otherManagerId,
                    scopedMemory =>
                        new AsUseCase<Guid, bool>(async given =>
                        {
                            await scopedMemory.NewBranch()
                                .Delete<Allocation>(given);
                            return true;
                        })
                ).Run(allocationId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RefusesAManagerToDeleteTheirTeam(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var managerId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        await new Seed<Employee>(
            new Employee(Guid.NewGuid(), "Ada"),
            new BelongingTeam(teamId, managerId)
        ).Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await memory.ScopedUseCase<Guid, bool>(
                    _ => managerId,
                    scopedMemory =>
                        new AsUseCase<Guid, bool>(async given =>
                        {
                            await scopedMemory.NewBranch()
                                .Delete<Team>(given);
                            return true;
                        })
                ).Run(teamId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RefusesAnEmployeeToDeleteTheirAllocation(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var allocationId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new Seed<Employee>(
            ada,
            new BelongingTeam(Guid.NewGuid()),
            new BelongingAllocation(allocationId, monday, monday, 100)
        ).Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await memory.ScopedUseCase<Guid, bool>(
                    _ => ada.EmployeeId,
                    scopedMemory =>
                        new AsUseCase<Guid, bool>(async given =>
                        {
                            await scopedMemory.NewBranch()
                                .Delete<Allocation>(given);
                            return true;
                        })
                ).Run(allocationId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_HidesTheAllocationOfAColleague_ReadById(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var allocationId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new Seed<Employee>(
            new Employee(Guid.NewGuid(), "Ada"),
            new BelongingAllocation(allocationId, monday, monday, 100)
        ).Plant(memory);

        Assert.False(
            await memory.ScopedUseCase<Guid, bool>(
                _ => Guid.NewGuid(),
                scopedMemory =>
                    new AsUseCase<Guid, bool>(given =>
                        scopedMemory.Recall()
                            .Entities<Allocation>()
                            .Entity(given)
                            .Match(allocation => true, _ => false)
                    )
            ).Run(allocationId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(PeakLoadsWarpedFreshMemoriesBundle))]
    public async Task Run_AnswersThroughTheWarpOfTheMemory(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var managerId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new Seed<Employee>(
            new Employee(Guid.NewGuid(), "Grace"),
            new BelongingTeam(managerId),
            new BelongingAllocation(monday, friday, 30)
        ).Plant(memory);

        Assert.Equal(
            [70],
            (
                await memory.ScopedUseCase(
                    wish => wish.ViewerId,
                    scopedMemory => new EmployeesByPeakLoad(scopedMemory.Recall())
                ).Run(new(managerId, monday, friday))
            ).Select(listed => listed.PeakLoad.CapacityPercent)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(PeakLoadsWarpedFreshMemoriesBundle))]
    public async Task Run_AnswersThroughTheWarpOfTheMemoryWithinTheScope_OnTheBranchOfTheUseCase(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var grace = new Employee(Guid.NewGuid(), "Grace");
        var monday = new DateOnly(2026, 3, 2);
        await new Scenario(
            new Seed<Employee>(
                ada,
                new BelongingAllocation(monday, monday, 30)
            ),
            new Seed<Employee>(
                grace,
                new BelongingAllocation(monday, monday, 30)
            )
        ).Plant(memory);

        Assert.Equal(
            [70, 0],
            await memory.ScopedUseCase<Guid, IReadOnlyList<int>>(
                _ => ada.EmployeeId,
                scopedMemory =>
                    new AsUseCase<Guid, IReadOnlyList<int>>(async _ =>
                        await scopedMemory.NewBranch()
                            .Aggregate(
                                new PeakLoadsByEmployeesQuery([ada.EmployeeId, grace.EmployeeId], monday, monday)
                            ).Select(peakLoad => peakLoad.CapacityPercent)
                            .ToListAsync()
                    )
            ).Run(Guid.Empty)
        );
    }
}
