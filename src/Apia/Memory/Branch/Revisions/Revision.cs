namespace Apia.Memory.Branch.Revisions;

/// <summary>A mark for all entities of one kind, written anew by each commit that changes one of them.</summary>
public sealed record Revision<T>(Guid Id);
