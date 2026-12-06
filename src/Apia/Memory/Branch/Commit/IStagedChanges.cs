namespace Apia.Memory.Branch.Commit;

/// <summary>
/// The changes a branch staged, ready to be checked and written; ask <c>StaleReads()</c> first and write the
/// resolution after.
/// </summary>
public interface IStagedChanges
{
    /// <summary>
    /// The entities read whose store answer has moved since, changed and newly arrived alike, each named once;
    /// empty when every read holds.
    /// </summary>
    Task<IReadOnlyCollection<Changed>> StaleReads();

    /// <summary>
    /// These changes resolved to the ids they will be written under; an entity without an identifiable id
    /// throws here, before anything is written.
    /// </summary>
    IWriting Resolution();

    /// <summary>Every entity type these changes write, empty where they write nothing.</summary>
    IReadOnlyCollection<Type> WrittenTypes();
}
