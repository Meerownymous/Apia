using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Tests.Counting;

/// <summary>A feature whose stores note the ids of every read put to them in the given list.</summary>
public sealed class IdNotingFeature(List<IReadOnlyCollection<Guid>> askedIds) : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory) => memory;

    public IStores Imprinted<T>(IStores stores, ICountedReads reads) => new IdNotingStores(stores, askedIds);

    public IReadOnlyCollection<Type> CountedEntities<T>() => [];
}
