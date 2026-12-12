namespace ResourcePlanning.UseCases.Allocations.SharedQueries;

/// <summary>The share of an employee's capacity that is planned on their fullest day of a period.</summary>
public sealed record PeakLoad(Guid EmployeeId, int CapacityPercent);
