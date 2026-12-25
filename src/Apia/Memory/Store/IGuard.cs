namespace Apia.Memory.Store;

/// <summary>Turns for pieces of work, of which a limited number run at the same time.</summary>
public interface IGuard
{
    /// <summary>
    /// Runs the given work in a turn and gives its result; throws TimeoutException if it gets no turn.
    /// </summary>
    Task<TOutcome> Run<TOutcome>(Func<Task<TOutcome>> work);
}
