namespace ResourcePlanning.UseCases.Allocations;

/// <summary>The outcome that nothing was saved, for what the plan for the employee rests on changed meanwhile.</summary>
public readonly record struct StalePlan(Guid EmployeeId);
