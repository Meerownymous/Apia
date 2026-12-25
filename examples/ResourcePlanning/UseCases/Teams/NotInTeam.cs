namespace ResourcePlanning.UseCases.Teams;

/// <summary>The outcome that the employee is not in any team of the manager.</summary>
public readonly record struct NotInTeam(Guid EmployeeId);
