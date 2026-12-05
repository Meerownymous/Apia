namespace Apia.Memory.Store;

/// <summary>
/// A turn taken for the span of a piece of work and given back when it ends; its width sets how many pieces of
/// work run at once.
/// </summary>
/// <remarks>
/// <see cref="ProcessGuard"/> takes a turn inside the process. Give a PostgresMemory a guard as wide as its
/// connection pool.
/// </remarks>
public interface IGuard
{
    /// <summary>
    /// The outcome of the given work, run while this turn is held and given back however the work ends; a turn
    /// on a shared medium that stays taken throws TimeoutException.
    /// </summary>
    Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> work);
}
