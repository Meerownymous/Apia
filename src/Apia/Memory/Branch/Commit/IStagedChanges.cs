namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The changes a branch staged: the reads that have moved since, and the writing that stands on every read.
/// </summary>
public interface IStagedChanges
{
    /// <summary>
    /// The entities read whose store answer has moved since, changed and newly arrived alike, each named once;
    /// empty when every read holds.
    /// </summary>
    Task<IReadOnlyCollection<Changed>> StaleReads();

    /// <summary>Every entity these changes save or remove, each named once.</summary>
    IReadOnlyCollection<Changed> Writes();

    /// <summary>
    /// These changes resolved to the ids they will be written under, as a writing the stores refuse where a read
    /// has moved; an entity without an identifiable id throws here, before anything is written.
    /// </summary>
    IWriting Resolution();
}
