namespace ResourcePlanning.UseCases.Projects;

/// <summary>The outcome that the department has no such project.</summary>
public readonly record struct NoSuchProject(Guid ProjectId);
