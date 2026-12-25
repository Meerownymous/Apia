namespace Apia.Memory.Branch.Counts;

/// <summary>How many commits have written entities of one kind, such as posts.</summary>
public sealed record CommitCount(Guid Id, long Count);
