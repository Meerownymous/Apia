using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;

namespace Apia.Memory.Branch;

/// <summary>Stagings with changes and snapshot made by functions.</summary>
public abstract class StagingsEnvelope(
    IStagings inner,
    Func<IStores, IStagedChanges> storesAsChanges,
    Func<IStagings> snapshot,
    Func<IReadOnlyCollection<Type>, IStagings> kindsAsStagings
)
    : IStagings
{
    /// <summary>Stagings that behave as the given ones.</summary>
    public StagingsEnvelope(IStagings inner) : this(inner, inner.Changes, inner.Snapshot, inner.SharedStagings) { }

    public IStaging<T> Staging<T>() => inner.Staging<T>();

    public IStagedChanges Changes(IStores stores) => storesAsChanges(stores);

    public IStagings Snapshot() => snapshot();

    public IStagings SharedStagings(IReadOnlyCollection<Type> kinds) => kindsAsStagings(kinds);
}
