namespace ResourcePlanning.UseCases.Allocations;

/// <summary>Outcome: nothing saved, because the data behind the plan changed in the meantime.</summary>
public readonly record struct StalePlan(Guid EmployeeId);
