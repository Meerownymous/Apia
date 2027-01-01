using Apia;
using Apia.Memory;
using ResourcePlanning.UseCases.Allocations.SharedQueries;

namespace ResourcePlanning.UseCases.Employees.ByPeakLoad;

/// <summary>Every employee with their peak load in a period, highest first.</summary>
public sealed class EmployeesByPeakLoad(IRecall recall)
    : UseCaseEnvelope<EmployeesByPeakLoad.Wish, IReadOnlyList<EmployeesByPeakLoad.LoadedEmployee>>(async wish =>
    {
        var employees = await recall.Entities<Employee>()
            .All()
            .ToDictionaryAsync(employee => employee.EmployeeId);
        return await recall.Aggregate(new PeakLoadsQuery(employees.Keys, wish.FirstDay, wish.LastDay))
            .Select(peakLoad => new LoadedEmployee(peakLoad.EmployeeId, employees[peakLoad.EmployeeId].Name, peakLoad.CapacityPercent))
            .OrderByDescending(loadedEmployee => loadedEmployee.PeakPercent)
            .ThenBy(loadedEmployee => loadedEmployee.Name)
            .ToListAsync();
    })
{
    /// <summary>Wish to see the peak loads in a period.</summary>
    public sealed record Wish(Guid ViewerId, DateOnly FirstDay, DateOnly LastDay);

    /// <summary>Employee with the percent of their capacity that is planned on their busiest day.</summary>
    public sealed record LoadedEmployee(Guid EmployeeId, string Name, int PeakPercent);
}
