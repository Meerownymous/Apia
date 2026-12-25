using Apia;
using Apia.Memory;

namespace ResourcePlanning.UseCases.Allocations.ByEmployee;

/// <summary>Allocations of an employee, earliest first.</summary>
public sealed class AllocationsByEmployee(IRecall recall) : UseCaseEnvelope<AllocationsByEmployee.Wish, IReadOnlyList<Allocation>>(
    async wish =>
        await recall.Entities<Allocation>()
            .Matching(allocation => allocation.EmployeeId == wish.EmployeeId)
            .OrderBy(allocation => allocation.FirstDay)
            .ThenBy(allocation => allocation.AllocationId)
            .ToListAsync()
)
{
    /// <summary>Wish to see an employee's allocations.</summary>
    public sealed record Wish(Guid ViewerId, Guid EmployeeId);
}
