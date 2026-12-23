using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Blueprint;

/// <summary>An ability an entity has beyond being stored.</summary>
public interface IFeature
{
    /// <summary>The identities of what this feature stores for an entity.</summary>
    IIdentities Identities<T>();

    /// <summary>
    /// The given memory, offering this feature for an entity whose id the identities state, raw data kept in the contents.
    /// </summary>
    IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents);

    /// <summary>The given store of an entity, imprinted with this feature.</summary>
    IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts);
}
