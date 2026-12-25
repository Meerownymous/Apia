namespace Apia.Memory.Branch.Commit;

/// <summary>Saves and removals that wait to be written, with the reads they depend on.</summary>
public interface IStagedChanges
{
    /// <summary>The entities that changed since they were read, each named once.</summary>
    // An id that was read as empty counts too, if an entity is stored under it now.
    Task<IReadOnlyCollection<Changed>> StaleReads();

    /// <summary>Every entity that is saved or removed here, each named once.</summary>
    // An entity without a usable id throws.
    IReadOnlyCollection<Changed> Writes();

    /// <summary>
    /// Writes the saves and removals; throws <see cref="System.Data.DBConcurrencyException"/> if something read has
    /// changed since.
    /// </summary>
    Task Apply();
}
