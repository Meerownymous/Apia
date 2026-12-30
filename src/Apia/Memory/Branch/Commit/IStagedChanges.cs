namespace Apia.Memory.Branch.Commit;

/// <summary>Saves and removals not yet written, with the reads they depend on.</summary>
public interface IStagedChanges
{
    /// <summary>Entities that changed since they were read, each listed once.</summary>
    // An id that was empty when it was read counts too, if an entity is stored under it now.
    Task<IReadOnlyCollection<Changed>> StaleReads();

    /// <summary>Entities saved or removed here, each listed once.</summary>
    // Throws if an entity has no usable id.
    IReadOnlyCollection<Changed> Writes();

    /// <summary>Writes the saves and removals.</summary>
    // Throws if something read has changed since.
    Task Apply();
}
