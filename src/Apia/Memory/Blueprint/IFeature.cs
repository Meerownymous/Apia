using Apia.Identity;
using Apia.Memory.Store;

namespace Apia.Memory.Blueprint;

/// <summary>An ability an entity has beyond being stored.</summary>
public interface IFeature
{
    /// <summary>The identities of what this feature stores for an entity.</summary>
    IIdentities Identities<T>();

    /// <summary>The given memory, offering this feature for an entity whose id the identities state.</summary>
    IMemory Imprinted<T>(IIdentities identities, IMemory memory);

    /// <summary>The given stores, the store of the entity decorated as this feature needs it.</summary>
    IStores Decorated<T>(IStores stores, ICommitCounts counts);
}
