namespace Apia.Memory.Branch.Commit;

/// <summary>A write ready to happen with every id resolved, so it can fail only on the medium.</summary>
public interface IWriting
{
    /// <summary>Writes what this stands for; call it once, after every comparison has passed.</summary>
    Task Write();
}
