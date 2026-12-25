using Apia.Memory.Scope;
using Apia.Query;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Allocations.SharedQueries;

namespace ResourcePlanning.Tests.UseCases.Allocations.SharedQueries;

/// <summary>
/// A warp of <see cref="PeakLoadsQuery"/> that gives a fixed percent for each employee with an allocation in the
/// period.
/// </summary>
// Every other employee gets zero.
public sealed class GivenPeakLoadsWarp(int peakLoadPercent)
    : AggregateWarpEnvelope<PeakLoadsQuery.Terms, PeakLoad>(
        (terms, recall, scopes) =>
            PeakLoads(
                terms,
                peakLoadPercent,
                recall.Entities<Allocation>()
                    .Matching(
                        new IsInScope<Allocation>(scopes)
                            .Statement()
                    )
            )
    )
{
    /// <summary>
    /// The peak load of each employee: the fixed percent, or zero without an allocation in the period.
    /// </summary>
    private static async IAsyncEnumerable<PeakLoad> PeakLoads(
        PeakLoadsQuery.Terms terms,
        int peakLoadPercent,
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
                loadedEmployeeIds.Contains(employeeId) ? peakLoadPercent : 0
            );
    }
}
