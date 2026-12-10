namespace ResourcePlanning.UseCases.Allocations;

/// <summary>The outcome that what the plan for the employee rests on changed while it was made, and that nothing was saved.</summary>
public readonly record struct StalePlan(Guid EmployeeId);
