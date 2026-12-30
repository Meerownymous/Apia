namespace ResourcePlanning.UseCases.Allocations;

/// <summary>Outcome: the plan would exceed the employee's capacity, with the percent on their busiest day.</summary>
public readonly record struct Overbooked(Guid EmployeeId, int CapacityPercent);
