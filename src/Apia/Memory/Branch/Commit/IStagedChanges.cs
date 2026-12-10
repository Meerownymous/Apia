namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The changes a branch staged: the reads that have moved since, and what it saves and removes.
/// </summary>
public interface IStagedChanges
{
    /// <summary>
    /// The entities read whose store answer has moved since, changed and newly arrived alike, each named once;
    /// empty when every read holds.
    /// </summary>
    Task<IReadOnlyCollection<Changed>> StaleReads();

    /// <summary>
    /// Every entity these changes save or remove, each named once; an entity without an identifiable id throws here,
    /// so a commit step asks before it writes.
    /// </summary>
    IReadOnlyCollection<Changed> Writes();

    /// <summary>
    /// Writes these changes into their stores, once; a store refuses them with
    /// <see cref="System.Data.DBConcurrencyException"/> where a read has moved.
    /// </summary>
    Task Apply();
}
