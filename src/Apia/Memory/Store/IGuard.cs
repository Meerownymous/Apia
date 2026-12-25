namespace Apia.Memory.Store;

/// <summary>Turns for pieces of work, of which a limited number run at the same time.</summary>
public interface IGuard
{
    /// <summary>Result of the work, run in a turn.</summary>
    // Throws TimeoutException if it gets no turn.
    Task<TOutcome> Run<TOutcome>(Func<Task<TOutcome>> work);
}
