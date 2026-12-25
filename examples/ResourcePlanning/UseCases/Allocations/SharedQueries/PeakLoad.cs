namespace ResourcePlanning.UseCases.Allocations.SharedQueries;

/// <summary>Percent of an employee's capacity planned on their fullest day in a period.</summary>
public sealed record PeakLoad(Guid EmployeeId, int CapacityPercent);
