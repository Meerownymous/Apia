namespace ResourcePlanning.UseCases.Allocations;

/// <summary>An employee planned onto a project from the first day through the last, for a share of their capacity.</summary>
public sealed record Allocation(
    Guid AllocationId,
    Guid EmployeeId,
    Guid ProjectId,
    DateOnly FirstDay,
    DateOnly LastDay,
    int CapacityPercent
);
