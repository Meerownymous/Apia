using Apia;
using Apia.Memory;

namespace ResourcePlanning.UseCases.Allocations.ByEmployee;

/// <summary>Lists what an employee is planned for, earliest first.</summary>
public sealed class AllocationsByEmployee(IRecall recall) : UseCaseEnvelope<AllocationsByEmployee.Wish, IReadOnlyList<Allocation>>(
    async wish =>
        await recall.Entities<Allocation>()
            .Matching(allocation => allocation.EmployeeId == wish.EmployeeId)
            .OrderBy(allocation => allocation.FirstDay)
            .ThenBy(allocation => allocation.AllocationId)
            .ToListAsync()
)
{
    /// <summary>A viewer's wish to see what an employee is planned for.</summary>
    public sealed record Wish(Guid ViewerId, Guid EmployeeId);
}
