using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Blueprint;

/// <summary>Entities of a memory, each with its id, indexes and features.</summary>
public interface IBlueprint
{
    /// <summary>Identities of these entities and of what their features store.</summary>
    IIdentities Identities();

    /// <summary>Indexes of these entities.</summary>
    IIndexes Indexes();

    /// <summary>Memory with the features of these entities added.</summary>
    // The raw data of a feature is stored in the contents.
    IMemory Imprinted(IMemory memory, IContents contents);

    /// <summary>Store with the features of its entity added.</summary>
    IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts);
}
