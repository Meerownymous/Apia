namespace Apia.Memory.Store;

/// <summary>A guard that behaves as the given one.</summary>
public abstract class GuardEnvelope(IGuard inner) : IGuard
{
    public Task<TOutcome> Run<TOutcome>(Func<Task<TOutcome>> work) => inner.Run<TOutcome>(work);
}
