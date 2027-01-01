using Apia;
using Apia.Memory.Branch;
using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using Replycate;
using ResourcePlanning.Tests.Memory;
using ResourcePlanning.Tests.Scenarios;
using ResourcePlanning.UseCases;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Allocations.ByEmployee;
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
        await new PlantableEntity<Employee>(
            new Employee(Guid.NewGuid(), "Ada"),
            new BelongingTeam(managerId),
            new BelongingAllocation(
                allocationId,
                monday,
                monday.AddDays(4),
                100
            )
        ).Plant(memory);
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) => new AllocationDeletion(scopedMemory.Memorizing(), scopes)
        ).Run(new(managerId, allocationId));

        Assert.Empty(
            await memory.Entities<Allocation>()
                .All()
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
        await new PlantableEntity<Employee>(
            new Employee(Guid.NewGuid(), "Ada"),
            new BelongingTeam(managerId),
            new BelongingAllocation(
                allocationId,
                monday,
                monday.AddDays(4),
                100
            )
        ).Plant(memory);
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) => new AllocationDeletion(scopedMemory.Memorizing(), scopes)
        ).Run(new(managerId, allocationId));

        Assert.Empty(
            await memory.Entities<Allocation>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_RemovesTheAllocation_ByTheIdInTheListOfTheManager(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new PlantableEntity<Employee>(
            ada,
            new BelongingTeam(managerId),
            new BelongingAllocation(
                monday,
                monday.AddDays(4),
                100
            )
        ).Plant(memory);
        var listed = await memory.ScopedUseCase(
            wish => wish.ViewerId,
            scopedMemory => new AllocationsByEmployee(scopedMemory.Recall())
        ).Run(new(managerId, ada.EmployeeId));
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) => new AllocationDeletion(scopedMemory.Memorizing(), scopes)
        ).Run(new(managerId, listed.Single().AllocationId));

        Assert.Empty(
            await memory.Entities<Allocation>()
                .All()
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
                        (scopedMemory, scopes) => new AllocationDeletion(scopedMemory.Memorizing(), scopes)
                    ).Run(new(Guid.NewGuid(), Guid.NewGuid()))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchAllocation_WhenTheEmployeeIsInTheTeamOfAnotherManager(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var managerId = Guid.NewGuid();
        var allocationId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new Scenario(
            new PlantableEntity<Employee>(
                new Employee(Guid.NewGuid(), "Ada"),
                new BelongingTeam(Guid.NewGuid()),
                new BelongingAllocation(
                    allocationId,
                    monday,
                    monday.AddDays(4),
                    100
                )
            ),
            new PlantableEntity<Employee>(
                new Employee(Guid.NewGuid(), "Grace"),
                new BelongingTeam(managerId)
            )
        ).Plant(memory);

        Assert.IsType<NoSuchAllocation>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationDeletion(scopedMemory.Memorizing(), scopes)
                ).Run(new(managerId, allocationId))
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
            new PlantableEntity<Employee>(
                new Employee(Guid.NewGuid(), "Ada"),
                new BelongingTeam(Guid.NewGuid()),
                new BelongingAllocation(
                    allocationId,
                    monday,
                    monday.AddDays(4),
                    100
                )
            ),
            new PlantableEntity<Employee>(
                new Employee(Guid.NewGuid(), "Grace"),
                new BelongingTeam(managerId)
            )
        ).Plant(memory);
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) => new AllocationDeletion(scopedMemory.Memorizing(), scopes)
        ).Run(new(managerId, allocationId));

        Assert.Single(
            await memory.Entities<Allocation>()
                .All()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersConflict_WhenTheAllocationChangesMeanwhile(IFreshMemories memories)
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

        Assert.Equal<object>(
            new Conflict("The allocation or your team changed in the meantime. Try again."),
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) =>
                        new AllocationDeletion(
                            new CommitDelayingMemorizing(
                                scopedMemory.Memorizing(),
                                () =>
                                    new PlantableEntity<Employee>(
                                        ada,
                                        new BelongingAllocation(allocationId, monday, friday, 50)
                                    ).Plant(memory)
                            ),
                            scopes
                        )
                ).Run(new(managerId, allocationId))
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
        await new PlantableEntity<Employee>(
            ada,
            new BelongingTeam(managerId),
            new BelongingAllocation(allocationId, monday, friday, 100)
        ).Plant(memory);
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) =>
                new AllocationDeletion(
                    new CommitDelayingMemorizing(
                        scopedMemory.Memorizing(),
                        () =>
                            new PlantableEntity<Employee>(
                                ada,
                                new BelongingAllocation(allocationId, monday, friday, 50)
                            ).Plant(memory)
                    ),
                    scopes
                )
        ).Run(new(managerId, allocationId));

        Assert.Equal(
            [50],
            await memory.Entities<Allocation>()
                .Matching(allocation => allocation.EmployeeId == ada.EmployeeId)
                .Select(allocation => allocation.CapacityPercent)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersConflict_WhenTheEmployeeLeavesTheTeamMeanwhile(IFreshMemories memories)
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

        Assert.IsType<Conflict>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) =>
                        new AllocationDeletion(
                            new CommitDelayingMemorizing(
                                scopedMemory.Memorizing(),
                                () =>
                                    new PlantableEntity<Team>(new Team(teamId, managerId, "Development", []))
                                        .Plant(memory)
                            ),
                            scopes
                        )
                ).Run(new(managerId, allocationId))
            ).Value
        );
    }
}
