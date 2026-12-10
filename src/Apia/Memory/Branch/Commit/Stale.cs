namespace Apia.Memory.Branch.Commit;

/// <summary>The outcome of a commit that wrote nothing, since entities read for it have changed: <c>Changes</c> names every one.</summary>
public sealed record Stale(IReadOnlyCollection<Changed> Changes);
