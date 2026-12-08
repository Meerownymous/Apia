namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The outcome of a commit that wrote every staged change, and <c>Changes</c> names every entity it saved or removed.
/// </summary>
public sealed record Committed(IReadOnlyCollection<Changed> Changes);
