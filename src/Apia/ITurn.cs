namespace Apia;

/// <summary>
/// Exclusive access to the stores of one memory, taken for as long as a piece of work needs it. A
/// commit takes it across its comparison and its write, and a read takes it too, which is what keeps a
/// read from falling between the writes of one commit.
/// <para>
/// What the turn spans is the medium's: a process for a memory held in it, a directory for one on disk.
/// </para>
/// </summary>
public interface ITurn
{
    /// <summary>
    /// The outcome of the given work, run while the turn is held. The turn is released however the work
    /// ends, so work that throws leaves the next caller able to take it.
    /// </summary>
    Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> work);
}
