namespace Apia;

/// <summary>
/// Work run while something is held for it, and the outcome that work ends with. What is held, and how
/// far it reaches, belongs to whoever implements this: a process for a memory kept in one, a directory
/// for a memory on disk.
/// <para>
/// A memory holds its stores this way. A commit is run as held work across its comparison and its
/// write, and so is a read, which is what keeps a read from falling between the writes of one commit.
/// </para>
/// </summary>
public interface IHeldWork
{
    /// <summary>
    /// The outcome of the given work, run while the hold is in place. The hold is released however the
    /// work ends, so work that throws leaves the next caller able to take it.
    /// </summary>
    Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> work);
}
