namespace ResourcePlanning.UseCases.Employees;

/// <summary>A person of the department who can be planned onto projects.</summary>
public sealed record Employee(Guid EmployeeId, string Name);
