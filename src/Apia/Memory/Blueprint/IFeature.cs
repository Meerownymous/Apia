using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Blueprint;

/// <summary>A service that a memory gives an entity beyond storing it, such as blobs.</summary>
public interface IFeature
{
    /// <summary>The identities of what this feature stores for an entity.</summary>
    IIdentities Identities<T>();

    /// <summary>The given memory with this feature added for one entity.</summary>
    // A feature that has raw data keeps it in the contents.
    IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents);

    /// <summary>The given store with this feature added.</summary>
    IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts);
}
