namespace ResourcePlanning.UseCases.Allocations;

/// <summary>Plan for an employee to work on a project for some days, with a share of their capacity.</summary>
public sealed record Allocation(
    Guid AllocationId,
    Guid EmployeeId,
    Guid ProjectId,
    DateOnly FirstDay,
    DateOnly LastDay,
    int CapacityPercent
);
