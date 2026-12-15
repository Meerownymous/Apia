using Apia;
using Apia.Memory;
using ResourcePlanning.UseCases.Allocations.SharedQueries;

namespace ResourcePlanning.UseCases.Employees.ByPeakLoad;

/// <summary>Lists every employee with their peak load in a period, the highest load first.</summary>
public sealed class EmployeesByPeakLoad(IRecall recall)
    : UseCaseEnvelope<EmployeesByPeakLoad.Wish, IReadOnlyList<EmployeeAndPeakLoad>>(async wish =>
    {
        var employees = await recall.Entities<Employee>()
            .All()
            .ToDictionaryAsync(employee => employee.EmployeeId);
        return await recall.Aggregate(
            new PeakLoadsByEmployeesQuery(employees.Keys, wish.FirstDay, wish.LastDay)
        ).Select(peakLoad => new EmployeeAndPeakLoad(employees[peakLoad.EmployeeId], peakLoad))
            .OrderByDescending(loadedEmployee => loadedEmployee.PeakLoad.CapacityPercent)
            .ThenBy(loadedEmployee => loadedEmployee.Employee.Name)
            .ToListAsync();
    })
{
    /// <summary>A viewer's wish to see how loaded the department is from the first day through the last.</summary>
    public sealed record Wish(Guid ViewerId, DateOnly FirstDay, DateOnly LastDay);
}
