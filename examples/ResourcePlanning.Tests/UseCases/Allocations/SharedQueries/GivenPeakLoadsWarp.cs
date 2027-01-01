using Apia.Memory.Scope;
using Apia.Query;
using ResourcePlanning.UseCases.Allocations;
using ResourcePlanning.UseCases.Allocations.SharedQueries;

namespace ResourcePlanning.Tests.UseCases.Allocations.SharedQueries;

/// <summary>
/// Warp of <see cref="PeakLoadsQuery"/> that gives every employee with an allocation in the period the same fixed percent.
/// </summary>
// Every other employee gets zero.
public sealed class GivenPeakLoadsWarp(int peakLoadPercent)
    : AggregateWarpEnvelope<PeakLoadsQuery.Terms, PeakLoad>(
#pragma warning disable APIA7003_WarpRecall // stands for a warp on backends without SQL
        (terms, recall, scopes) =>
#pragma warning restore APIA7003_WarpRecall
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
