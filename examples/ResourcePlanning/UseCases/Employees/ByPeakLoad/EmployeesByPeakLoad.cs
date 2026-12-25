using Apia;
using Apia.Memory;
using ResourcePlanning.UseCases.Allocations.SharedQueries;

namespace ResourcePlanning.UseCases.Employees.ByPeakLoad;

/// <summary>Every employee with their peak load in a period, highest first.</summary>
public sealed class EmployeesByPeakLoad(IRecall recall)
    : UseCaseEnvelope<EmployeesByPeakLoad.Wish, IReadOnlyList<EmployeeAndPeakLoad>>(async wish =>
    {
        var employees = await recall.Entities<Employee>()
            .All()
            .ToDictionaryAsync(employee => employee.EmployeeId);
        return await recall.Aggregate(
            new PeakLoadsQuery(employees.Keys, wish.FirstDay, wish.LastDay)
        ).Select(peakLoad => new EmployeeAndPeakLoad(employees[peakLoad.EmployeeId], peakLoad))
            .OrderByDescending(loadedEmployee => loadedEmployee.PeakLoad.CapacityPercent)
            .ThenBy(loadedEmployee => loadedEmployee.Employee.Name)
            .ToListAsync();
    })
{
    /// <summary>Wish to see the peak loads in a period.</summary>
    public sealed record Wish(Guid ViewerId, DateOnly FirstDay, DateOnly LastDay);
}
