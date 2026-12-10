namespace Apia.Memory.Store;

/// <summary>Answers as the given <see cref="IGuard"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class GuardEnvelope(IGuard inner) : IGuard
{
    public Task<TOutcome> Outcome<TOutcome>(Func<Task<TOutcome>> work) => inner.Outcome<TOutcome>(work);
}
