namespace ResourcePlanning.UseCases.Allocations.SharedQueries;

/// <summary>Percent of an employee's capacity that is planned on their busiest day in a period.</summary>
public sealed record PeakLoad(Guid EmployeeId, int CapacityPercent);
