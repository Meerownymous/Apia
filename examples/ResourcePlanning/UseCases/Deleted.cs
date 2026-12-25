namespace ResourcePlanning.UseCases;

/// <summary>The outcome that something was deleted, with its id.</summary>
public readonly record struct Deleted(Guid Id);
