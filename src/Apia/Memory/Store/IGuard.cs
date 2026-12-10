namespace Apia.Memory.Store;

/// <summary>
/// Turns for pieces of work, each taken before the work and given back after it; as many run at once as the guard is
/// wide.
/// </summary>
public interface IGuard
{
    /// <summary>
    /// The outcome of the given work, run while a turn is held that is given back however the work ends; a turn that
    /// stays out of reach throws TimeoutException.
    /// </summary>
    Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> work);
}
