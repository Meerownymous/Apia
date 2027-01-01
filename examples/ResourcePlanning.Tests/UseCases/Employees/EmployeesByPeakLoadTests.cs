using Apia.Test.Shared.Backends;
using Apia.Test.Shared.Planting;
using ResourcePlanning.Tests.Memory;
using ResourcePlanning.Tests.Scenarios;
using ResourcePlanning.UseCases;
using ResourcePlanning.UseCases.Employees;
using ResourcePlanning.UseCases.Employees.ByPeakLoad;
using Xunit;

namespace ResourcePlanning.Tests.UseCases.Employees;

public sealed class EmployeesByPeakLoadTests
{
    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsTheEmployeeWithTheHighestLoadFirst(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var managerId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new Scenario(
            new PlantableEntity<Employee>(
                new Employee(Guid.NewGuid(), "Ada"),
                new BelongingAllocation(monday, friday, 20)
            ),
            new PlantableEntity<Employee>(
                new Employee(Guid.NewGuid(), "Grace"),
                new BelongingTeam(managerId),
                new BelongingAllocation(monday, friday, 30)
            )
        ).Plant(memory);

        Assert.Equal(
            [("Grace", 30), ("Ada", 20)],
            (
                await memory.ScopedUseCase(
                    wish => wish.ViewerId,
                    scopedMemory => new EmployeesByPeakLoad(scopedMemory.Recall())
                ).Run(new(managerId, monday, friday))
            ).Select(listed => (listed.Name, listed.PeakPercent))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsTheEmployeeWithTheirId(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new PlantableEntity<Employee>(
            ada,
            new BelongingAllocation(monday, friday, 20)
        ).Plant(memory);

        Assert.Equal(
            [new EmployeesByPeakLoad.LoadedEmployee(ada.EmployeeId, "Ada", 20)],
            await new EmployeesByPeakLoad(memory.Recall())
                .Run(new(ada.EmployeeId, monday, friday))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsAnEmployeeWithoutAllocations(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var managerId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new Scenario(
            new PlantableEntity<Employee>(new Employee(Guid.NewGuid(), "Ada")),
            new PlantableEntity<Employee>(
                new Employee(Guid.NewGuid(), "Grace"),
                new BelongingTeam(managerId),
                new BelongingAllocation(monday, friday, 30)
            )
        ).Plant(memory);

        Assert.Equal(
            [("Grace", 30), ("Ada", 0)],
            (
                await memory.ScopedUseCase(
                    wish => wish.ViewerId,
                    scopedMemory => new EmployeesByPeakLoad(scopedMemory.Recall())
                ).Run(new(managerId, monday, friday))
            ).Select(listed => (listed.Name, listed.PeakPercent))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsEmployeesOfTheSameLoadByName(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var managerId = Guid.NewGuid();
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new Scenario(
            new PlantableEntity<Employee>(
                new Employee(Guid.NewGuid(), "Ada"),
                new BelongingAllocation(monday, friday, 30)
            ),
            new PlantableEntity<Employee>(
                new Employee(Guid.NewGuid(), "Grace"),
                new BelongingTeam(managerId),
                new BelongingAllocation(monday, friday, 30)
            )
        ).Plant(memory);

        Assert.Equal(
            [("Ada", 30), ("Grace", 30)],
            (
                await memory.ScopedUseCase(
                    wish => wish.ViewerId,
                    scopedMemory => new EmployeesByPeakLoad(scopedMemory.Recall())
                ).Run(new(managerId, monday, friday))
            ).Select(listed => (listed.Name, listed.PeakPercent))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_ListsTheEmployeeAlone_WhenTheyPlanNobody(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var monday = new DateOnly(2026, 3, 2);
        var friday = monday.AddDays(4);
        await new Scenario(
            new PlantableEntity<Employee>(
                ada,
                new BelongingAllocation(monday, friday, 60)
            ),
            new PlantableEntity<Employee>(
                new Employee(Guid.NewGuid(), "Grace"),
                new BelongingTeam(Guid.NewGuid()),
                new BelongingAllocation(monday, friday, 30)
            )
        ).Plant(memory);

        Assert.Equal(
            [("Ada", 60)],
            (
                await memory.ScopedUseCase(
                    wish => wish.ViewerId,
                    scopedMemory => new EmployeesByPeakLoad(scopedMemory.Recall())
                ).Run(new(ada.EmployeeId, monday, friday))
            ).Select(listed => (listed.Name, listed.PeakPercent))
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_AddsUpTheAllocationsOfTheFullestDay(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var monday = new DateOnly(2026, 3, 2);
        var wednesday = monday.AddDays(2);
        var friday = monday.AddDays(4);
        await new PlantableEntity<Employee>(
            ada,
            new BelongingAllocation(monday, wednesday, 30),
            new BelongingAllocation(wednesday, friday, 40)
        ).Plant(memory);

        Assert.Equal(
            70,
            (
                await new EmployeesByPeakLoad(memory.Recall())
                    .Run(new(ada.EmployeeId, monday, friday))
            ).Single()
                .PeakPercent
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_CountsTheFirstDayOfThePeriod(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var monday = new DateOnly(2026, 3, 2);
        var wednesday = monday.AddDays(2);
        await new PlantableEntity<Employee>(
            ada,
            new BelongingAllocation(monday, wednesday, 30)
        ).Plant(memory);

        Assert.Equal(
            30,
            (
                await new EmployeesByPeakLoad(memory.Recall())
                    .Run(
                        new(
                            ada.EmployeeId,
                            wednesday,
                            monday.AddDays(4)
                        )
                    )
            ).Single()
                .PeakPercent
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_CountsTheLastDayOfThePeriod(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var monday = new DateOnly(2026, 3, 2);
        var wednesday = monday.AddDays(2);
        await new PlantableEntity<Employee>(
            ada,
            new BelongingAllocation(
                wednesday,
                monday.AddDays(4),
                30
            )
        ).Plant(memory);

        Assert.Equal(
            30,
            (
                await new EmployeesByPeakLoad(memory.Recall())
                    .Run(new(ada.EmployeeId, monday, wednesday))
            ).Single()
                .PeakPercent
        );
    }

    [SkippableTheory]
    [ClassData(typeof(FreshMemoriesBundle))]
    public async Task Run_LeavesOutTheDaysAroundThePeriod(IFreshMemories memories)
    {
        var memory = memories.Memory();
        var ada = new Employee(Guid.NewGuid(), "Ada");
        var monday = new DateOnly(2026, 3, 2);
        var wednesday = monday.AddDays(2);
        await new PlantableEntity<Employee>(
            ada,
            new BelongingAllocation(
                monday,
                monday.AddDays(1),
                90
            ),
            new BelongingAllocation(wednesday, wednesday, 10),
            new BelongingAllocation(
                monday.AddDays(3),
                monday.AddDays(4),
                80
            )
        ).Plant(memory);

        Assert.Equal(
            10,
            (
                await new EmployeesByPeakLoad(memory.Recall())
                    .Run(new(ada.EmployeeId, wednesday, wednesday))
            ).Single()
                .PeakPercent
        );
    }
}
