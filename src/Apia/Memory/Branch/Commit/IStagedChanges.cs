namespace Apia.Memory.Branch.Commit;

/// <summary>The changes a branch staged, ready to be checked and written.</summary>
public interface IStagedChanges
{
    /// <summary>The entities read whose store answer has moved since, changed and newly arrived alike, each named once; empty when every read holds.</summary>
    Task<IReadOnlyCollection<Changed>> StaleReads();

    /// <summary>These changes resolved to the ids they will be written under.</summary>
    IWriting Resolution();
}
