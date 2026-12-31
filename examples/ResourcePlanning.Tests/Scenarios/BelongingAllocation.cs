using Apia.Test.Shared.Planting;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Employees;

namespace ResourcePlanning.Tests.Scenarios;

/// <summary>Allocation for the employee it belongs to.</summary>
public sealed class BelongingAllocation(Guid allocationId, DateOnly firstDay, DateOnly lastDay, int capacityPercent)
    : BelongingEnvelope<Employee>(employee =>
        new PlantableEntity<Allocation>(new Allocation(allocationId, employee.EmployeeId, Guid.NewGuid(), firstDay, lastDay, capacityPercent))
    )
{
    /// <summary>Allocation with a new id.</summary>
    public BelongingAllocation(DateOnly firstDay, DateOnly lastDay, int capacityPercent)
        : this(Guid.NewGuid(), firstDay, lastDay, capacityPercent) { }
}
