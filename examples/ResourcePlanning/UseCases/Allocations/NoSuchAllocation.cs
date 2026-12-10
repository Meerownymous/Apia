namespace ResourcePlanning.UseCases.Allocations;

/// <summary>The outcome that the department has no such allocation.</summary>
public readonly record struct NoSuchAllocation(Guid AllocationId);
