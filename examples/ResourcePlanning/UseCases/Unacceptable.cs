namespace ResourcePlanning.UseCases;

/// <summary>The outcome that a request cannot be taken as it was given, saying why.</summary>
public sealed record Unacceptable(string Reason);
