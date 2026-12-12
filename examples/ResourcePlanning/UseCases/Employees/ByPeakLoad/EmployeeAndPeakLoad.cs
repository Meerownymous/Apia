using ResourcePlanning.UseCases.Allocations.SharedQueries;

namespace ResourcePlanning.UseCases.Employees.ByPeakLoad;

/// <summary>An employee with their peak load in a period.</summary>
public sealed record EmployeeAndPeakLoad(Employee Employee, PeakLoad PeakLoad);
