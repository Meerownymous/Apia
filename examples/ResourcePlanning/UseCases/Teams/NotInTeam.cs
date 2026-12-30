namespace ResourcePlanning.UseCases.Teams;

/// <summary>Outcome: the employee is not in any of the manager's teams.</summary>
public readonly record struct NotInTeam(Guid EmployeeId);
