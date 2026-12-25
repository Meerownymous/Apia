using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Blueprint;

/// <summary>The entities of a memory, each with its id, its indexes and its features.</summary>
public interface IBlueprint
{
    /// <summary>The identities of these entities and of what their features store.</summary>
    IIdentities Identities();

    /// <summary>The indexes of these entities.</summary>
    IIndexes Indexes();

    /// <summary>The given memory with the features of these entities added.</summary>
    // A feature that has raw data keeps it in the contents.
    IMemory Imprinted(IMemory memory, IContents contents);

    /// <summary>
    /// The given store with the features of its entity added, or unchanged if the entity is not in this blueprint.
    /// </summary>
    IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts);
}
