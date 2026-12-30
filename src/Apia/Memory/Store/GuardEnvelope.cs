namespace Apia.Memory.Store;

/// <summary>Guard that behaves like the given one.</summary>
public abstract class GuardEnvelope(IGuard inner) : IGuard
{
    public Task<TOutcome> Run<TOutcome>(Func<Task<TOutcome>> work) => inner.Run<TOutcome>(work);
}
