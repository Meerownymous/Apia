namespace Apia.Memory.Branch.Commit;

/// <summary>Saves and removals not yet written, with the reads they depend on.</summary>
public interface IStagedChanges
{
    /// <summary>Entities that changed since they were read, each named once.</summary>
    // An id read as empty counts too, if an entity is stored under it now.
    Task<IReadOnlyCollection<Changed>> StaleReads();

    /// <summary>Entities saved or removed here, each named once.</summary>
    // An entity without a usable id throws.
    IReadOnlyCollection<Changed> Writes();

    /// <summary>Writes the saves and removals.</summary>
    // Throws if something read has changed since.
    Task Apply();
}
