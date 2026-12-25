namespace ResourcePlanning.UseCases.Allocations;

/// <summary>Outcome: the department has no such allocation.</summary>
public readonly record struct NoSuchAllocation(Guid AllocationId);
