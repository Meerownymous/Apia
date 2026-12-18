using Apia.Identity;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Store;

/// <summary>The feature of an entity whose reads, unwarped, test in the app what the backend cannot translate.</summary>
public sealed class UnwarpedFilteringFeature : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory) => memory;

    public IStores Imprinted<T>(IStores stores, ICountedReads reads, ICommitCounts counts) =>
        new FilteringByConditionStores<T>(stores);
}
