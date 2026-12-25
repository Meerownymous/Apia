namespace ResourcePlanning.UseCases;

/// <summary>The outcome that a request has invalid values, with the reason.</summary>
public sealed record Unacceptable(string Reason);
