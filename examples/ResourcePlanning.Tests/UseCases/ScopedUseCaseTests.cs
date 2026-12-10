using Apia;
using Apia.Test.Shared.Seeding;
using ResourcePlanning.Tests.Backend;
using ResourcePlanning.Tests.Scenarios;
using ResourcePlanning.UseCases;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Employees;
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
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new Seed<Employee>(
            ada,
            new BelongingTeam(managerId)
        )
            .Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await memory.ScopedUseCase<Allocation, bool>(
                    _ => managerId,
                    scopedMemory =>
                        new AsUseCase<Allocation, bool>(async given =>
                        {
                            await scopedMemory.Branches()
                                .Branch()
                                .Save(given);
                            return true;
                        })
                )
                    .Run(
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
        var managerId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new Seed<Employee>(
            ada,
            new BelongingTeam(managerId)
        )
            .Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await memory.ScopedUseCase<Allocation, bool>(
                    _ => ada.EmployeeId,
                    scopedMemory =>
                        new AsUseCase<Allocation, bool>(async given =>
                        {
                            await scopedMemory.Branches()
                                .Branch()
                                .Save(given);
                            return true;
                        })
                )
                    .Run(
                        new Allocation(Guid.NewGuid(), ada.EmployeeId, Guid.NewGuid(), monday, monday, 100)
                    )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RefusesAManagerToExtendTheirTeam(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        await new Seed<Employee>(
            ada,
            new BelongingTeam(managerId)
        )
            .Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await memory.ScopedUseCase<Team, bool>(
                    _ => managerId,
                    scopedMemory =>
                        new AsUseCase<Team, bool>(async given =>
                        {
                            await scopedMemory.Branches()
                                .Branch()
                                .Save(given);
                            return true;
                        })
                )
                    .Run(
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
        var managerId = Guid.NewGuid();
        await new Seed<Employee>(
            ada,
            new BelongingTeam(managerId)
        )
            .Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await memory.ScopedUseCase<Team, bool>(
                    _ => ada.EmployeeId,
                    scopedMemory =>
                        new AsUseCase<Team, bool>(async given =>
                        {
                            await scopedMemory.Branches()
                                .Branch()
                                .Save(given);
                            return true;
                        })
                )
                    .Run(
                        new Team(Guid.NewGuid(), ada.EmployeeId, "Development", [ada.EmployeeId])
                    )
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RefusesAManagerToDeleteAnAllocationOfAnotherTeam(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var otherManagerId = Guid.NewGuid();
        var allocationId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new Scenario(
            new Seed<Employee>(
                ada,
                new BelongingTeam(managerId),
                new BelongingAllocation(allocationId, monday, monday, 100)
            ),
            new Seed<Employee>(
                new Employee(Guid.NewGuid(), "Grace"),
                new BelongingTeam(otherManagerId)
            )
        )
            .Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await memory.ScopedUseCase<Guid, bool>(
                    _ => otherManagerId,
                    scopedMemory =>
                        new AsUseCase<Guid, bool>(async given =>
                        {
                            await scopedMemory.Branches()
                                .Branch()
                                .Delete<Allocation>(given);
                            return true;
                        })
                )
                    .Run(allocationId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RefusesAManagerToDeleteTheirTeam(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        await new Seed<Employee>(
            ada,
            new BelongingTeam(teamId, managerId)
        )
            .Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await memory.ScopedUseCase<Guid, bool>(
                    _ => managerId,
                    scopedMemory =>
                        new AsUseCase<Guid, bool>(async given =>
                        {
                            await scopedMemory.Branches()
                                .Branch()
                                .Delete<Team>(given);
                            return true;
                        })
                )
                    .Run(teamId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RefusesAnEmployeeToDeleteTheirAllocation(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var allocationId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new Seed<Employee>(
            ada,
            new BelongingTeam(managerId),
            new BelongingAllocation(allocationId, monday, monday, 100)
        )
            .Plant(memory);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(
            async () =>
                await memory.ScopedUseCase<Guid, bool>(
                    _ => ada.EmployeeId,
                    scopedMemory =>
                        new AsUseCase<Guid, bool>(async given =>
                        {
                            await scopedMemory.Branches()
                                .Branch()
                                .Delete<Allocation>(given);
                            return true;
                        })
                )
                    .Run(allocationId)
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_HidesTheAllocationOfAColleague_ReadById(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var allocationId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new Seed<Employee>(
            ada,
            new BelongingAllocation(allocationId, monday, monday, 100)
        )
            .Plant(memory);

        Assert.False(
            await memory.ScopedUseCase<Guid, bool>(
                _ => Guid.NewGuid(),
                scopedMemory =>
                    new AsUseCase<Guid, bool>(given =>
                        scopedMemory.Recall()
                            .Entity<Allocation>(given)
                            .Match(_ => true, _ => false)
                    )
            )
                .Run(allocationId)
        );
    }
}
