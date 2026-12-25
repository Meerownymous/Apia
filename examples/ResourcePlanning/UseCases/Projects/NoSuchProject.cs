namespace ResourcePlanning.UseCases.Projects;

/// <summary>Outcome: the department has no such project.</summary>
public readonly record struct NoSuchProject(Guid ProjectId);
