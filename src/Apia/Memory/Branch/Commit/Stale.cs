namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The outcome of a commit that wrote nothing: <c>Changes</c> names every entity read whose version moved, and
/// <c>Answers</c> every question whose answer changed.
/// </summary>
public sealed record Stale(IReadOnlyCollection<Changed> Changes, IReadOnlyCollection<ChangedAnswer> Answers)
{
    /// <summary>The outcome that names entities alone.</summary>
    public Stale(IReadOnlyCollection<Changed> changes) : this(changes, Array.Empty<ChangedAnswer>())
    {
    }
}
