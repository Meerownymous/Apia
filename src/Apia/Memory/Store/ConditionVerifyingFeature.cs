using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Store;

/// <summary>The feature of an entity read only by conditions in Apia's condition language; any other throws.</summary>
public sealed class ConditionVerifyingFeature : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents) => memory;

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) =>
        new ConditionVerifyingStore<T>(store);
}
