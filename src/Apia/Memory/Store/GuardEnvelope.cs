namespace Apia.Memory.Store;

/// <summary>A guard that answers as the one given.</summary>
public abstract class GuardEnvelope(IGuard inner) : IGuard
{
    public Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> work) => inner.Outcome<TOutcome>(work);
}
