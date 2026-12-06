namespace Apia.Memory.Branch.Commit;

/// <summary>A write ready to happen with every id resolved, so it can fail only on the medium.</summary>
public interface IWriting
{
    /// <summary>
    /// Writes what this stands for, once; a writing that stands on reads is refused with
    /// <see cref="System.Data.DBConcurrencyException"/> where one of them has moved.
    /// </summary>
    Task Write();
}
