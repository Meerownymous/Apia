using Apia;
using Apia.Memory;
using Apia.Query;

namespace ResourcePlanning.UseCases.Allocations.SharedQueries;

/// <summary>A query for the peak load of each of the given employees in a period.</summary>
// The first and the last day belong to the period.
public sealed class PeakLoadsQuery(IReadOnlyCollection<Guid> employeeIds, DateOnly firstDay, DateOnly lastDay)
    : AggregateQueryEnvelope<PeakLoad>(
        new TermedAggregateQuery<PeakLoadsQuery.Terms, PeakLoad>(
            new Terms(employeeIds, firstDay, lastDay),
            (terms, recall) =>
                PeakLoads(recall, terms.EmployeeIds.ToHashSet(), terms.FirstDay, terms.LastDay)
        )
    )
{
    /// <summary>The employees, and the first and last day of the period.</summary>
    public sealed record Terms(IReadOnlyCollection<Guid> EmployeeIds, DateOnly FirstDay, DateOnly LastDay);

    private static async IAsyncEnumerable<PeakLoad> PeakLoads(
        IRecall recall, HashSet<Guid> employeeIds, DateOnly firstDay, DateOnly lastDay
    )
    {
        var allocations = await recall
            .Entities<Allocation>()
            .Matching(
                allocation => employeeIds.Contains(allocation.EmployeeId),
                allocation => allocation.FirstDay <= lastDay,
                allocation => allocation.LastDay >= firstDay
            ).ToLookupAsync(allocation => allocation.EmployeeId);
        foreach (var employeeId in employeeIds)
            yield return new PeakLoad(
                employeeId,
                PeakPercent(allocations[employeeId].ToList())
            );
    }

    /// <summary>The percent that these allocations need on their fullest day.</summary>
    private static int PeakPercent(IReadOnlyCollection<Allocation> allocations) =>
        allocations
            // The load rises only on a day when an allocation begins, so one of these days is the fullest.
            .Select(allocation => PercentOn(allocation.FirstDay, allocations))
            .DefaultIfEmpty(0)
            .Max();

    /// <summary>The percent that these allocations need on this day.</summary>
    private static int PercentOn(DateOnly day, IReadOnlyCollection<Allocation> allocations) =>
        allocations.Where(allocation => allocation.FirstDay <= day && allocation.LastDay >= day)
            .Sum(allocation => allocation.CapacityPercent);
}
