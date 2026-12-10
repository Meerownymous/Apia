using Apia.Memory.Store;

namespace Apia.Memory.Branch.Commit;

/// <summary>Answers as the given <see cref="IChangesOverStores"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class ChangesOverStoresEnvelope : IChangesOverStores
{
    private readonly Func<IStores, IStagedChanges> inner;

    /// <summary>Answers as the given lambda does.</summary>
    public ChangesOverStoresEnvelope(Func<IStores, IStagedChanges> inner) => this.inner = inner;

    /// <summary>Answers as the one given.</summary>
    public ChangesOverStoresEnvelope(IChangesOverStores inner) : this(inner.Changes) { }

    public IStagedChanges Changes(IStores stores) => inner(stores);
}
