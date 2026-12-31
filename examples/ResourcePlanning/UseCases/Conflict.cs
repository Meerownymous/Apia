namespace ResourcePlanning.UseCases;

/// <summary>Outcome: somebody else changed the data in the meantime.</summary>
// It is empty, because the entities that changed stay inside the use case.
#pragma warning disable SNIP1008_EmptyObject
public readonly record struct Conflict;
#pragma warning restore SNIP1008_EmptyObject
