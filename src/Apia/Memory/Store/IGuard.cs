namespace Apia.Memory.Store;

/// <summary>Something taken for the span of a piece of work and given back when it ends; each class names what it takes and who may share it.</summary>
public interface IGuard
{
    /// <summary>The outcome of the given work, run while this is taken; it is given back however the work ends.</summary>
    Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> work);
}
