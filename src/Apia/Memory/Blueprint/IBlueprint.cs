using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Blueprint;

/// <summary>Entities, each with its id, its indexes and its features.</summary>
public interface IBlueprint
{
    /// <summary>The identities of these entities, and of what their features store.</summary>
    IIdentities Identities();

    /// <summary>The indexes of these entities.</summary>
    IIndexes Indexes();

    /// <summary>The given memory, offering the features of these entities as well, any raw data kept in the contents.</summary>
    IMemory Imprinted(IMemory memory, IContents contents);

    /// <summary>The given store, imprinted with the features of its entity where it is one of these.</summary>
    IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts);
}
