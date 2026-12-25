namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The outcome of a commit that wrote nothing, with the entities and the answers that changed since they were read.
/// </summary>
public sealed record Stale(IReadOnlyCollection<Changed> Changes, IReadOnlyCollection<ChangedAnswer> Answers)
{
    /// <summary>An outcome with changed entities only.</summary>
    public Stale(IReadOnlyCollection<Changed> changes) : this(changes, Array.Empty<ChangedAnswer>())
    {
    }
}
