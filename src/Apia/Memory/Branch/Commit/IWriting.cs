namespace Apia.Memory.Branch.Commit;

/// <summary>
/// A write that is ready to happen: everything it needs is already resolved, so what is left can fail
/// only on the medium. Staged changes become one of these once every id is known.
/// </summary>
public interface IWriting
{
    /// <summary>Writes what this stands for.</summary>
    Task Write();
}
