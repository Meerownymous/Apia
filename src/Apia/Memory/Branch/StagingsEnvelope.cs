using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>The given stagings, whose changes and snapshot come from the functions.</summary>
public abstract class StagingsEnvelope(
    IStagings inner,
    Func<IStores, IStagedChanges> storesAsChanges,
    Func<IStagings> snapshot
)
    : IStagings
{
    /// <summary>The stagings that behave as the given ones.</summary>
    public StagingsEnvelope(IStagings inner) : this(inner, inner.Changes, inner.Snapshot) { }

    public IStaging<T> Staging<T>() => inner.Staging<T>();

    public IStagedChanges Changes(IStores stores) => storesAsChanges(stores);

    public IStagings Snapshot() => snapshot();
}
