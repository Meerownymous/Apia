namespace ResourcePlanning.UseCases.Allocations;

/// <summary>The outcome that the employee would be planned beyond capacity, naming what their fullest day would take.</summary>
public readonly record struct Overbooked(Guid EmployeeId, int CapacityPercent);
