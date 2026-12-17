using Apia.Identity;
using Apia.Memory.Blueprint;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Store;

/// <summary>
/// The feature of a seldom written entity, whose store answers a read of all entities again while their commit count
/// stands.
/// </summary>
public sealed class SeldomWrittenFeature : IFeature
{
    public IIdentities Identities<T>() => new EmptyIdentities();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory) => memory;

    public IStores Imprinted<T>(IStores stores, ICountedReads reads) => new RememberingStores<T>(stores, reads);

    public IReadOnlyCollection<Type> CountedEntities<T>() => [typeof(T)];
}
