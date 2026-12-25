using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Store;

/// <summary>The feature that allows conditions that the backend cannot translate.</summary>
// The app tests such a condition on each entity that the backend gives.
public sealed class UnwarpedFilteringFeature : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents) => memory;

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) =>
        new FilteringByConditionStore<T>(store);
}
