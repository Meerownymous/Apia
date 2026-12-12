namespace ResourcePlanning.UseCases.Teams;

/// <summary>The outcome that the employee is in none of the manager's teams.</summary>
public readonly record struct NotInTeam(Guid EmployeeId);
