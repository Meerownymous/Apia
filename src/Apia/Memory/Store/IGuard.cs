namespace Apia.Memory.Store;

/// <summary>
/// Turns for pieces of work, each taken before the work and given back after it; as many run at once as the guard is
/// wide.
/// </summary>
public interface IGuard
{
    /// <summary>
    /// Runs the given work while a turn is held that is given back however the work ends, and answers as it does; a turn
    /// that stays out of reach throws TimeoutException.
    /// </summary>
    Task<TOutcome> Run<TOutcome>(Func<Task<TOutcome>> work);
}
