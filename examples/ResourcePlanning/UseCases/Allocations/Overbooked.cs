namespace ResourcePlanning.UseCases.Allocations;

/// <summary>Outcome: the plan would exceed the employee's capacity, with the percent of their fullest day.</summary>
public readonly record struct Overbooked(Guid EmployeeId, int CapacityPercent);
