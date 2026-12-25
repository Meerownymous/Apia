namespace Apia.Memory.Branch.Commit;

/// <summary>Outcome of a commit that wrote nothing, with entities and answers changed since they were read.</summary>
public sealed record Stale(IReadOnlyCollection<Changed> Changes, IReadOnlyCollection<ChangedAnswer> Answers)
{
    /// <summary>Changed entities only.</summary>
    public Stale(IReadOnlyCollection<Changed> changes) : this(changes, Array.Empty<ChangedAnswer>())
    {
    }
}
