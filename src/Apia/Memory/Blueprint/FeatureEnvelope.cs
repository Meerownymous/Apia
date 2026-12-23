using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Blueprint;

/// <summary>A feature that answers as the one given.</summary>
public abstract class FeatureEnvelope(IFeature inner) : IFeature
{
    public IIdentities Identities<T>() => inner.Identities<T>();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents) =>
        inner.Imprinted<T>(identities, memory, contents);

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) =>
        inner.Imprinted<T>(store, reads, counts);
}
