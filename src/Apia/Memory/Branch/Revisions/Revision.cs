namespace Apia.Memory.Branch.Revisions;

/// <summary>Mark for all entities of one kind, renewed by each commit that changes one.</summary>
public sealed record Revision<T>(Guid Id);
