namespace Apia.Memory.Branch.Counts;

/// <summary>Number of commits that wrote entities of one kind, such as posts.</summary>
public sealed record CommitCount(Guid Id, long Count);
