namespace Apia.Memory.Branch.Commit;

/// <summary>Outcome of a commit that wrote nothing, with the entities and answers that have changed since they were read.</summary>
public sealed record Stale(IReadOnlyCollection<Changed> Changes, IReadOnlyCollection<ChangedAnswer> Answers)
{
    /// <summary>Outcome with changed entities only.</summary>
    public Stale(IReadOnlyCollection<Changed> changes) : this(changes, Array.Empty<ChangedAnswer>())
    {
    }
}
