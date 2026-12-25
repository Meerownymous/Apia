namespace ResourcePlanning.UseCases.Employees;

/// <summary>Person who can be planned onto projects.</summary>
public sealed record Employee(Guid EmployeeId, string Name);
