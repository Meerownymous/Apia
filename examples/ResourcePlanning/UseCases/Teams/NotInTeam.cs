namespace ResourcePlanning.UseCases.Teams;

/// <summary>Outcome: the employee is in no team of the manager.</summary>
public readonly record struct NotInTeam(Guid EmployeeId);
