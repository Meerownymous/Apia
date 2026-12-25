using Apia.Test.Shared.Seeding;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Employees;

namespace ResourcePlanning.Tests.Scenarios;

/// <summary>Allocation of the employee it belongs to.</summary>
public sealed class BelongingAllocation(Guid allocationId, DateOnly firstDay, DateOnly lastDay, int capacityPercent)
    : BelongingEnvelope<Employee>(employee =>
        new Seed<Allocation>(
            new Allocation(allocationId, employee.EmployeeId, Guid.NewGuid(), firstDay, lastDay, capacityPercent)
        )
    )
{
    /// <summary>Allocation with a new id.</summary>
    public BelongingAllocation(DateOnly firstDay, DateOnly lastDay, int capacityPercent)
        : this(Guid.NewGuid(), firstDay, lastDay, capacityPercent) { }
}
