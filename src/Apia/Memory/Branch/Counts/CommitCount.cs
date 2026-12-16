namespace Apia.Memory.Branch.Counts;

/// <summary>The number of commits that have written one entity, under an id of that entity's own.</summary>
public sealed record CommitCount(Guid Id, long Count);
