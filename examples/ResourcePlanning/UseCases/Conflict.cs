namespace ResourcePlanning.UseCases;

/// <summary>Outcome: the data changed in the meantime.</summary>
public sealed record Conflict(string Reason);
