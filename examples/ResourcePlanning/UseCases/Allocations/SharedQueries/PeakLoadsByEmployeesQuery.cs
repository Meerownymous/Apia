using Apia;
using Apia.Memory;
using Apia.Query;

namespace ResourcePlanning.UseCases.Allocations.SharedQueries;

/// <summary>The peak load of each of the employees from the first day through the last, both included.</summary>
public sealed class PeakLoadsByEmployeesQuery(IReadOnlyCollection<Guid> employeeIds, DateOnly firstDay, DateOnly lastDay)
    : AggregateQueryEnvelope<PeakLoad>(
        new TermedAggregateQuery<PeakLoadsByEmployeesQuery.Terms, PeakLoad>(
            new Terms(employeeIds, firstDay, lastDay),
            (terms, recall) =>
                PeakLoads(recall, terms.EmployeeIds.ToHashSet(), terms.FirstDay, terms.LastDay)
        )
    )
{
    /// <summary>The employees whose peak loads the query answers, and the first and last day of the period.</summary>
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

    /// <summary>What the allocations take on their fullest day.</summary>
    private static int PeakPercent(IReadOnlyCollection<Allocation> allocations) =>
        allocations
            // The load rises on the days an allocation begins, so one of them is the fullest.
            .Select(allocation => PercentOn(allocation.FirstDay, allocations))
            .DefaultIfEmpty(0)
            .Max();

    /// <summary>What the allocations take on the day.</summary>
    private static int PercentOn(DateOnly day, IReadOnlyCollection<Allocation> allocations) =>
        allocations.Where(allocation => allocation.FirstDay <= day && allocation.LastDay >= day)
            .Sum(allocation => allocation.CapacityPercent);
}
