namespace ResourcePlanning.UseCases.Allocations;

/// <summary>The outcome that nothing was saved, because the data behind the plan changed in the meantime.</summary>
public readonly record struct StalePlan(Guid EmployeeId);
