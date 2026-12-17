using Apia.Identity;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Blueprint;

/// <summary>A feature that answers as the one given.</summary>
public abstract class FeatureEnvelope(IFeature inner) : IFeature
{
    public IIdentities Identities<T>() => inner.Identities<T>();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory) =>
        inner.Imprinted<T>(identities, memory);

    public IStores Imprinted<T>(IStores stores, ICountedReads reads) => inner.Imprinted<T>(stores, reads);

    public IReadOnlyCollection<Type> CountedEntities<T>() => inner.CountedEntities<T>();
}
