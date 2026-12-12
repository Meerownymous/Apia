namespace ResourcePlanning.UseCases;

/// <summary>The outcome of a deletion that took place, naming what is gone.</summary>
public readonly record struct Deleted(Guid Id);
