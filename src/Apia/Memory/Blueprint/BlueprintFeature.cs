using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;

namespace Apia.Memory.Blueprint;

/// <summary>All features of a blueprint's entities as one.</summary>
public sealed class BlueprintFeature(IBlueprint blueprint) : IFeature
{
    public IIdentities Identities<T>() => blueprint.Identities();

    public IIndexes Indexes<T>() => blueprint.Indexes();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents) =>
        blueprint.Imprinted(memory, contents);

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) =>
        blueprint.Imprinted(store, reads, counts);
}
