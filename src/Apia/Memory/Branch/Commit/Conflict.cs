namespace Apia.Memory.Branch.Commit;

/// <summary>Refusal because somebody else changed the data in the meantime.</summary>
// It is empty, so that no internal data leaves a use case.
#pragma warning disable SNIP1008_EmptyObject
public readonly record struct Conflict;
#pragma warning restore SNIP1008_EmptyObject
