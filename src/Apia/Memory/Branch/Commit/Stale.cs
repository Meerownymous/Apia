namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The outcome of a commit that wrote nothing, since what was read for it has changed: <c>Changes</c> names every
/// entity read by id, and <c>Answers</c> every question that is answered differently now.
/// </summary>
/// <remarks>
/// Nothing is tried again by itself: a use case either runs again on a new branch, which reads what stands now, or
/// tells its caller what changed.
/// </remarks>
public sealed record Stale(IReadOnlyCollection<Changed> Changes, IReadOnlyCollection<ChangedAnswer> Answers)
{
    /// <summary>The outcome that names entities alone.</summary>
    public Stale(IReadOnlyCollection<Changed> changes) : this(changes, Array.Empty<ChangedAnswer>())
    {
    }
}
