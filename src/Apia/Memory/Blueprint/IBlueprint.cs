using Apia.Identity;
using Apia.Indexes;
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

    /// <summary>The given memory, offering the features of these entities as well.</summary>
    IMemory Imprinted(IMemory memory);

    /// <summary>The given stores, the store of each entity imprinted with its features.</summary>
    IStores Imprinted(IStores stores, ICountedReads reads);

    /// <summary>The entities whose commits a memory of these entities counts.</summary>
    IReadOnlyCollection<Type> CountedEntities();
}
