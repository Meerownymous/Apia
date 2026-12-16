using Apia.Memory.Scope;
using Apia.Query;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Allocations.SharedQueries;

namespace ResourcePlanning.Tests.UseCases.Allocations.SharedQueries;

/// <summary>
/// A warp of <see cref="PeakLoadsByEmployeesQuery"/> answering the given percent for each employee with an allocation in
/// scope and in the period, and zero for every other.
/// </summary>
public sealed class GivenPeakLoadsWarp(int capacityPercent)
    : AggregateWarpEnvelope<PeakLoadsByEmployeesQuery.Terms, PeakLoad>(
        (terms, recall, scopes) =>
            PeakLoads(
                terms,
                capacityPercent,
                recall.Entities<Allocation>()
                    .Matching(
                        new IsInScope<Allocation>(scopes)
                            .Statement()
                    )
            )
    )
{
    /// <summary>The given percent for each employee of the terms with one of the allocations in the period, zero for every other.</summary>
    private static async IAsyncEnumerable<PeakLoad> PeakLoads(
        PeakLoadsByEmployeesQuery.Terms terms,
        int capacityPercent,
        IAsyncEnumerable<Allocation> allocations
    )
    {
        var loadedEmployeeIds = await allocations
            .Where(allocation => allocation.FirstDay <= terms.LastDay && allocation.LastDay >= terms.FirstDay)
            .Select(allocation => allocation.EmployeeId)
            .ToHashSetAsync();
        foreach (var employeeId in terms.EmployeeIds)
            yield return new PeakLoad(
                employeeId,
                loadedEmployeeIds.Contains(employeeId) ? capacityPercent : 0
            );
    }
}
