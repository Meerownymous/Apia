using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>A feature that leaves the entity as it is, noting the counts its stores see in the given list.</summary>
public sealed class CountNotingFeature(List<ICommitCounts> notedCounts) : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory) => memory;

    public IStores Decorated<T>(IStores stores, ICommitCounts counts)
    {
        notedCounts.Add(counts);
        return stores;
    }
}
