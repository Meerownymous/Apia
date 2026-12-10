using Apia.Memory.Store;

namespace Apia.Memory.Branch.Commit;

/// <summary>Answers as the given <see cref="IChangesOverStores"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class ChangesOverStoresEnvelope : IChangesOverStores
{
    private readonly IChangesOverStores inner;

    /// <summary>Answers as the one given.</summary>
    public ChangesOverStoresEnvelope(IChangesOverStores inner) => this.inner = inner;

    public IStagedChanges Changes(IStores stores) => inner.Changes(stores);

    public void StageInto(IStagings stagings) => inner.StageInto(stagings);
}
