using Apia.Test.Shared.Seeding;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Employees;

namespace ResourcePlanning.Tests.Scenarios;

/// <summary>An allocation of the employee it belongs to, for the given days and percent of capacity.</summary>
public sealed class BelongingAllocation(Guid allocationId, DateOnly firstDay, DateOnly lastDay, int capacityPercent)
    : BelongingEnvelope<Employee>(employee =>
        new Seed<Allocation>(
            new Allocation(allocationId, employee.EmployeeId, Guid.NewGuid(), firstDay, lastDay, capacityPercent)
        )
    )
{
    /// <summary>An allocation under an id of its own.</summary>
    public BelongingAllocation(DateOnly firstDay, DateOnly lastDay, int capacityPercent)
        : this(Guid.NewGuid(), firstDay, lastDay, capacityPercent) { }
}
