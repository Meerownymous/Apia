namespace Apia.Memory.Branch.Commit;

/// <summary>Outcome of a commit that wrote everything, with each entity saved or removed.</summary>
public sealed record Committed(IReadOnlyCollection<Changed> Changes);
