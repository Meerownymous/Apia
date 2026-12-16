using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;

namespace Apia.Tests.Counting;

/// <summary>A feature whose stores note the ids of every question they are asked in the given list.</summary>
public sealed class IdNotingFeature(List<IReadOnlyCollection<Guid>> askedIds) : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory) => memory;

    public IStores Decorated<T>(IStores stores, ICommitCounts counts) => new IdNotingStores(stores, askedIds);
}
