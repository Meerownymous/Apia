namespace Apia.Memory.Branch.Commit;

/// <summary>Saves and removals waiting to be written, and the reads they rest on.</summary>
public interface IStagedChanges
{
    /// <summary>
    /// The entities read whose stored version has moved since, changed and newly arrived alike, each named once;
    /// empty when every read holds.
    /// </summary>
    Task<IReadOnlyCollection<Changed>> StaleReads();

    /// <summary>Every entity that is saved or removed, each named once; an entity without an identifiable id throws.</summary>
    IReadOnlyCollection<Changed> Writes();

    /// <summary>
    /// Writes the saves and removals, once; throws <see cref="System.Data.DBConcurrencyException"/> where a read has
    /// moved.
    /// </summary>
    Task Apply();
}
