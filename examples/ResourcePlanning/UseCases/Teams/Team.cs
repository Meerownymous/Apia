namespace ResourcePlanning.UseCases.Teams;

/// <summary>Employees who are planned by the same manager.</summary>
// The manager is an employee too.
public sealed record Team(Guid TeamId, Guid ManagerId, string Name, IReadOnlyList<Guid> MemberIds);
