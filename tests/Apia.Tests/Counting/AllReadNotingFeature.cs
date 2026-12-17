using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Tests.Counting;

/// <summary>A feature whose stores note the entity of every read of all entities in the given list.</summary>
public sealed class AllReadNotingFeature(List<Type> allReads) : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory) => memory;

    public IStores Imprinted<T>(IStores stores, ICountedReads reads) => new AllReadNotingStores(stores, allReads);

    public IReadOnlyCollection<Type> CountedEntities<T>() => [];
}
