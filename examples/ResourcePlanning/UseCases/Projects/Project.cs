namespace ResourcePlanning.UseCases.Projects;

/// <summary>Work that employees are planned onto.</summary>
public sealed record Project(Guid ProjectId, string Name);
