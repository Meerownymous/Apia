using Apia;
using Apia.Test.Shared.Seeding;
using OneOf;
using ResourcePlanning.Tests.Backend;
using ResourcePlanning.Tests.Branches;
using ResourcePlanning.Tests.Scenarios;
using ResourcePlanning.UseCases;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Allocations.Creation;
using ResourcePlanning.UseCases.Employees;
using ResourcePlanning.UseCases.Projects;
using ResourcePlanning.UseCases.Teams;
using Xunit;

namespace ResourcePlanning.Tests.UseCases.Allocations;

public sealed class AllocationCreationTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PlansTheEmployee(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new PlannableEmployee(ada, managerId, relaunch)
            .Plant(memory);
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
        )
            .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, friday, 60));

        Assert.Equal(
            (relaunch.ProjectId, monday, friday, 60),
            await memory.Matching<Allocation>(allocation => allocation.EmployeeId == ada.EmployeeId)
                .Select(allocation => (allocation.ProjectId, allocation.FirstDay, allocation.LastDay, allocation.CapacityPercent))
                .SingleAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PlansTheEmployee_UpToFullCapacity(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new PlannableEmployee(
            ada,
            managerId,
            relaunch,
            new BelongingAllocation(monday, friday, 60)
        )
            .Plant(memory);

        Assert.IsType<Allocation>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, friday, 40))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PlansTheEmployee_ForASingleDay(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        await new PlannableEmployee(ada, managerId, relaunch)
            .Plant(memory);

        Assert.IsType<Allocation>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, monday, 100))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PlansTheEmployee_FromTheDayAfterAFullAllocationEnds(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        await new PlannableEmployee(
            ada,
            managerId,
            relaunch,
            new BelongingAllocation(
                monday,
                monday.AddDays(2),
                100
            )
        )
            .Plant(memory);

        Assert.IsType<Allocation>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(
                        new(
                            managerId,
                            ada.EmployeeId,
                            relaunch.ProjectId,
                            monday.AddDays(3),
                            monday.AddDays(4),
                            100
                        )
                    )
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PlansTheEmployee_UpToTheDayBeforeAFullAllocationBegins(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        await new PlannableEmployee(
            ada,
            managerId,
            relaunch,
            new BelongingAllocation(
                monday.AddDays(3),
                monday.AddDays(4),
                100
            )
        )
            .Plant(memory);

        Assert.IsType<Allocation>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(
                        new(
                            managerId,
                            ada.EmployeeId,
                            relaunch.ProjectId,
                            monday,
                            monday.AddDays(2),
                            100
                        )
                    )
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PlansTheEmployee_WhenTheOtherAllocationsFollowOneAnother(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new PlannableEmployee(
            ada,
            managerId,
            relaunch,
            new BelongingAllocation(
                monday,
                monday.AddDays(2),
                60
            ),
            new BelongingAllocation(
                monday.AddDays(3),
                friday,
                60
            )
        )
            .Plant(memory);

        Assert.IsType<Allocation>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, friday, 40))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsOverbooked_WhenAllocationsOfTheSameDaysExceedCapacity(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new PlannableEmployee(
            ada,
            managerId,
            relaunch,
            new BelongingAllocation(monday, friday, 60)
        )
            .Plant(memory);

        Assert.IsType<Overbooked>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, friday, 41))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsOverbooked_WhenOnlyTheLastDayExceedsCapacity(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var wednesday = monday.AddDays(2);
        await new PlannableEmployee(
            ada,
            managerId,
            relaunch,
            new BelongingAllocation(
                wednesday,
                monday.AddDays(4),
                60
            )
        )
            .Plant(memory);

        Assert.IsType<Overbooked>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, wednesday, 60))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsOverbooked_WhenOnlyTheFirstDayExceedsCapacity(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var wednesday = monday.AddDays(2);
        await new PlannableEmployee(
            ada,
            managerId,
            relaunch,
            new BelongingAllocation(monday, wednesday, 60)
        )
            .Plant(memory);

        Assert.IsType<Overbooked>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(
                        new(
                            managerId,
                            ada.EmployeeId,
                            relaunch.ProjectId,
                            wednesday,
                            monday.AddDays(4),
                            60
                        )
                    )
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsOverbooked_WhenOtherAllocationsMeetOnADayWithinThePeriod(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var wednesday = monday.AddDays(2);
        var friday = monday.AddDays(4);
        await new PlannableEmployee(
            ada,
            managerId,
            relaunch,
            new BelongingAllocation(monday, wednesday, 40),
            new BelongingAllocation(wednesday, friday, 40)
        )
            .Plant(memory);

        Assert.IsType<Overbooked>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, friday, 30))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsOverbooked_WhenALongAllocationSurroundsThePeriod(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var wednesday = monday.AddDays(2);
        await new PlannableEmployee(
            ada,
            managerId,
            relaunch,
            new BelongingAllocation(
                monday,
                monday.AddDays(4),
                60
            )
        )
            .Plant(memory);

        Assert.IsType<Overbooked>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, wednesday, wednesday, 60))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsOverbooked_WhenAShortAllocationLiesWithinThePeriod(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var wednesday = monday.AddDays(2);
        await new PlannableEmployee(
            ada,
            managerId,
            relaunch,
            new BelongingAllocation(wednesday, wednesday, 60)
        )
            .Plant(memory);

        Assert.IsType<Overbooked>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(
                        new(
                            managerId,
                            ada.EmployeeId,
                            relaunch.ProjectId,
                            monday,
                            monday.AddDays(4),
                            60
                        )
                    )
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_NamesThePeakLoad_WhenOverbooked(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var wednesday = monday.AddDays(2);
        var friday = monday.AddDays(4);
        await new PlannableEmployee(
            ada,
            managerId,
            relaunch,
            new BelongingAllocation(monday, wednesday, 40),
            new BelongingAllocation(wednesday, friday, 50)
        )
            .Plant(memory);

        Assert.Equal(
            new Overbooked(ada.EmployeeId, 120),
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, friday, 30))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesThePlanAsItWas_WhenOverbooked(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new PlannableEmployee(
            ada,
            managerId,
            relaunch,
            new BelongingAllocation(monday, friday, 60)
        )
            .Plant(memory);
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
        )
            .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, friday, 60));

        Assert.Equal(
            [60],
            await memory.Matching<Allocation>(allocation => allocation.EmployeeId == ada.EmployeeId)
                .Select(allocation => allocation.CapacityPercent)
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesTheAllocationsOfOthersUncounted(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new Scenario(
            new Seed<Project>(relaunch),
            new Seed<Employee>(
                ada,
                new BelongingTeam(managerId)
            ),
            new Seed<Employee>(
                new Employee(Guid.NewGuid(), "Grace"),
                new BelongingTeam(managerId),
                new BelongingAllocation(monday, friday, 100)
            )
        )
            .Plant(memory);

        Assert.IsType<Allocation>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, friday, 100))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNoSuchProject_WhenTheProjectIsUnknown(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new Scenario(
            new Seed<Employee>(
                ada,
                new BelongingTeam(managerId)
            )
        )
            .Plant(memory);

        Assert.IsType<NoSuchProject>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(
                        new(
                            managerId,
                            ada.EmployeeId,
                            Guid.NewGuid(),
                            monday,
                            monday.AddDays(4),
                            60
                        )
                    )
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PlansNobody_WhenTheProjectIsUnknown(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        await new Scenario(
            new Seed<Employee>(
                ada,
                new BelongingTeam(managerId)
            )
        )
            .Plant(memory);
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
        )
            .Run(
                new(
                    managerId,
                    ada.EmployeeId,
                    Guid.NewGuid(),
                    monday,
                    monday.AddDays(4),
                    60
                )
            );

        Assert.Empty(
            await memory.All<Allocation>()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNotInTeam_WhenTheEmployeeIsInTheTeamOfAnotherManager(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        await new Scenario(
            new Seed<Project>(relaunch),
            new Seed<Employee>(
                ada,
                new BelongingTeam(Guid.NewGuid())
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
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(
                        new(
                            managerId,
                            ada.EmployeeId,
                            relaunch.ProjectId,
                            monday,
                            monday.AddDays(4),
                            60
                        )
                    )
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PlansNobody_WhenTheEmployeeIsInTheTeamOfAnotherManager(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        await new Scenario(
            new Seed<Project>(relaunch),
            new Seed<Employee>(
                ada,
                new BelongingTeam(Guid.NewGuid())
            ),
            new Seed<Employee>(
                new Employee(Guid.NewGuid(), "Grace"),
                new BelongingTeam(managerId)
            )
        )
            .Plant(memory);
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
        )
            .Run(
                new(
                    managerId,
                    ada.EmployeeId,
                    relaunch.ProjectId,
                    monday,
                    monday.AddDays(4),
                    60
                )
            );

        Assert.Empty(
            await memory.All<Allocation>()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNotInTeam_WhenAnEmployeePlansThemself(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        await new PlannableEmployee(ada, Guid.NewGuid(), relaunch)
            .Plant(memory);

        Assert.IsType<NotInTeam>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(
                        new(
                            ada.EmployeeId,
                            ada.EmployeeId,
                            relaunch.ProjectId,
                            monday,
                            monday.AddDays(4),
                            60
                        )
                    )
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenThePeriodEndsBeforeItBegins(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        await new PlannableEmployee(ada, managerId, relaunch)
            .Plant(memory);

        Assert.IsType<Unacceptable>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(
                        new(
                            managerId,
                            ada.EmployeeId,
                            relaunch.ProjectId,
                            monday.AddDays(4),
                            monday,
                            60
                        )
                    )
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenTheShareIsZero(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        await new PlannableEmployee(ada, managerId, relaunch)
            .Plant(memory);

        Assert.IsType<Unacceptable>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(
                        new(
                            managerId,
                            ada.EmployeeId,
                            relaunch.ProjectId,
                            monday,
                            monday.AddDays(4),
                            0
                        )
                    )
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenTheShareIsNegative(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        await new PlannableEmployee(ada, managerId, relaunch)
            .Plant(memory);

        Assert.IsType<Unacceptable>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(
                        new(
                            managerId,
                            ada.EmployeeId,
                            relaunch.ProjectId,
                            monday,
                            monday.AddDays(4),
                            -60
                        )
                    )
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsUnacceptable_WhenTheShareIsBeyondFullCapacity(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        await new PlannableEmployee(ada, managerId, relaunch)
            .Plant(memory);

        Assert.IsType<Unacceptable>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(
                        new(
                            managerId,
                            ada.EmployeeId,
                            relaunch.ProjectId,
                            monday,
                            monday.AddDays(4),
                            101
                        )
                    )
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_PlansNobody_WhenTheShareIsNegative(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        await new PlannableEmployee(ada, managerId, relaunch)
            .Plant(memory);
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
        )
            .Run(
                new(
                    managerId,
                    ada.EmployeeId,
                    relaunch.ProjectId,
                    monday,
                    monday.AddDays(4),
                    -60
                )
            );

        Assert.Empty(
            await memory.All<Allocation>()
                .ToListAsync()
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_IsOverbooked_WhenAnotherManagerPlannedTheRest(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var otherManagerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new Scenario(
            new Seed<Project>(relaunch),
            new Seed<Employee>(
                ada,
                new BelongingTeam(managerId),
                new BelongingTeam(otherManagerId)
            )
        )
            .Plant(memory);
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
        )
            .Run(new(otherManagerId, ada.EmployeeId, relaunch.ProjectId, monday, friday, 60));

        Assert.IsType<Overbooked>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) => new AllocationCreation(scopedMemory.Branches(), scopes)
                )
                    .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, friday, 60))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersStalePlan_WhenAnAllocationArrivesMeanwhile(IFreshMemories memories)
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
                                        new BelongingAllocation(monday, friday, 30)
                                    )
                                        .Plant(memory)
                            ),
                            scopes
                        )
                )
                    .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, friday, 30))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesOnlyTheArrivedAllocation_WhenThePlanIsStale(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new PlannableEmployee(ada, managerId, relaunch)
            .Plant(memory);
        await memory.ScopedUseCase(
            wish => wish.ManagerId,
            (scopedMemory, scopes) =>
                new AllocationCreation(
                    new CommitDelayingBranches(
                        scopedMemory.Branches(),
                        () =>
                            new Seed<Employee>(
                                ada,
                                new BelongingAllocation(monday, friday, 50)
                            )
                                .Plant(memory)
                    ),
                    scopes
                )
        )
            .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, friday, 30));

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

        Assert.IsType<StalePlan>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) =>
                        new AllocationCreation(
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
    public async Task Run_AnswersStalePlan_WhenTheTeamGoesToAnotherManagerMeanwhile(IFreshMemories memories)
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

        Assert.IsType<StalePlan>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) =>
                        new AllocationCreation(
                            new CommitDelayingBranches(
                                scopedMemory.Branches(),
                                () =>
                                    new Seed<Team>(
                                        new Team(teamId, Guid.NewGuid(), "Development", [ada.EmployeeId])
                                    )
                                        .Plant(memory)
                            ),
                            scopes
                        )
                )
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
    public async Task Run_PlansTheEmployee_WhenAnAllocationOfSomeoneElseArrivesMeanwhile(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new PlannableEmployee(ada, managerId, relaunch)
            .Plant(memory);

        Assert.IsType<Allocation>(
            (
                await memory.ScopedUseCase(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) =>
                        new AllocationCreation(
                            new CommitDelayingBranches(
                                scopedMemory.Branches(),
                                () =>
                                    new Seed<Employee>(
                                        new Employee(Guid.NewGuid(), "Grace"),
                                        new BelongingAllocation(monday, friday, 30)
                                    )
                                        .Plant(memory)
                            ),
                            scopes
                        )
                )
                    .Run(new(managerId, ada.EmployeeId, relaunch.ProjectId, monday, friday, 30))
            ).Value
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AnswersNotInTeam_WhenTheEmployeeJoinsTheTeamMeanwhile(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var managerId = Guid.NewGuid();
        var teamId = Guid.NewGuid();
        var relaunch = new Project(Guid.NewGuid(), "Relaunch");
        var monday = new DateOnly(2026, 3, 2);
        await new Scenario(
            new Seed<Project>(relaunch),
            new Seed<Employee>(ada),
            new Seed<Team>(
                new Team(teamId, managerId, "Development", [])
            )
        )
            .Plant(memory);

        Assert.IsType<NotInTeam>(
            (
                await memory.ScopedUseCase<AllocationCreation.Wish, OneOf<Allocation, NoSuchProject, NotInTeam, Unacceptable, Overbooked, StalePlan>>(
                    wish => wish.ManagerId,
                    (scopedMemory, scopes) =>
                        new AsUseCase<AllocationCreation.Wish, OneOf<Allocation, NoSuchProject, NotInTeam, Unacceptable, Overbooked, StalePlan>>(async wish =>
                        {
                            await new Seed<Team>(
                                new Team(teamId, managerId, "Development", [ada.EmployeeId])
                            )
                                .Plant(memory);
                            return await new AllocationCreation(scopedMemory.Branches(), scopes)
                                .Run(wish);
                        })
                )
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
}
