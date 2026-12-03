namespace Apia;

/// <summary>
/// Sole use of something for the span of a piece of work: the work runs while nothing else has what
/// this guards. What that is belongs to whoever implements this — a process for a memory kept in one,
/// a directory for a memory on disk.
/// <para>
/// The stores of a memory are reached this way. A commit runs as one piece of work across its
/// comparison and its write, and so does a read, which is what keeps a read from falling between the
/// writes of one commit.
/// </para>
/// </summary>
public interface IExclusiveUse
{
    /// <summary>
    /// The outcome of the given work, run while nothing else has what this guards. It is given back
    /// however the work ends, so work that throws leaves the next caller able to take it.
    /// </summary>
    Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> work);
}
