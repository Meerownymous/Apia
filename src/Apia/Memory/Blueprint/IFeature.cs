using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Blueprint;

/// <summary>Service a memory gives an entity beyond storing it, such as blobs.</summary>
public interface IFeature
{
    /// <summary>Identities of what this feature stores for an entity.</summary>
    IIdentities Identities<T>();

    /// <summary>Memory with this feature added for one entity.</summary>
    // Raw data of the feature lies in the contents.
    IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents);

    /// <summary>Store with this feature added.</summary>
    IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts);
}
