namespace Apia.Memory.Store;

/// <summary>
/// Something taken for the span of a piece of work and given back when that work ends, with the work
/// run in between. What is taken, and who else may hold it at the same instant, each class says for
/// itself in its own name — a process taken alone, a directory taken alone, a directory's lock file
/// taken together with every other reader.
/// <para>
/// The stores of a memory are reached through one. A commit is run as one piece of work across its
/// comparison and its write, so nothing comes between them, and a read is run as one too.
/// </para>
/// </summary>
public interface IGuard
{
    /// <summary>
    /// The outcome of the given work, run while this is taken. It is given back however the work ends,
    /// so work that throws leaves the next caller able to take it.
    /// </summary>
    Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> work);
}
