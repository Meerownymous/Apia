namespace ResourcePlanning.UseCases.Teams;

/// <summary>Employees planned by one manager, who is an employee as well; an employee may be in several teams.</summary>
public sealed record Team(Guid TeamId, Guid ManagerId, string Name, IReadOnlyList<Guid> MemberIds);
