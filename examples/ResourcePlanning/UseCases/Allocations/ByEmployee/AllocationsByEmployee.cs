using Apia;
using Apia.Memory;

namespace ResourcePlanning.UseCases.Allocations.ByEmployee;

/// <summary>Allocations of an employee, earliest first.</summary>
public sealed class AllocationsByEmployee(IRecall recall) : UseCaseEnvelope<AllocationsByEmployee.Wish, IReadOnlyList<AllocationsByEmployee.PlannedWork>>(
    async wish =>
        await recall.Entities<Allocation>()
            .Matching(allocation => allocation.EmployeeId == wish.EmployeeId)
            .OrderBy(allocation => allocation.FirstDay)
            .ThenBy(allocation => allocation.AllocationId)
            .Select(allocation =>
                new PlannedWork(
                    allocation.AllocationId,
                    allocation.ProjectId,
                    allocation.FirstDay,
                    allocation.LastDay,
                    allocation.CapacityPercent
                )
            ).ToListAsync()
)
{
    /// <summary>Wish to see an employee's allocations.</summary>
    public sealed record Wish(Guid ViewerId, Guid EmployeeId);

    /// <summary>Work on a project for some days, with the share of capacity it takes.</summary>
    public sealed record PlannedWork(
        Guid AllocationId,
        Guid ProjectId,
        DateOnly FirstDay,
        DateOnly LastDay,
        int CapacityPercent
    );
}
