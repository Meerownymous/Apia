using Apia.Identity;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Blueprint;

/// <summary>An ability an entity has beyond being stored.</summary>
public interface IFeature
{
    /// <summary>The identities of what this feature stores for an entity.</summary>
    IIdentities Identities<T>();

    /// <summary>The given memory, offering this feature for an entity whose id the identities state.</summary>
    IMemory Imprinted<T>(IIdentities identities, IMemory memory);

    /// <summary>The given stores, the store of the entity imprinted with this feature.</summary>
    IStores Imprinted<T>(IStores stores, ICountedReads reads);

    /// <summary>The entities whose commits a memory counts for an entity with this feature.</summary>
    IReadOnlyCollection<Type> CountedEntities<T>();
}
