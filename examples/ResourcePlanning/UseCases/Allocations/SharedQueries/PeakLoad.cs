namespace ResourcePlanning.UseCases.Allocations.SharedQueries;

/// <summary>The percent of an employee's capacity that is planned on their fullest day in a period.</summary>
public sealed record PeakLoad(Guid EmployeeId, int CapacityPercent);
