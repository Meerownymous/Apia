using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;

namespace Apia.Memory.Blueprint;

/// <summary>The features of all entities of a blueprint as one feature.</summary>
public sealed class BlueprintFeature(IBlueprint blueprint) : IFeature
{
    public IIdentities Identities<T>() => blueprint.Identities();

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents) =>
        blueprint.Imprinted(memory, contents);

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) =>
        blueprint.Imprinted(store, reads, counts);
}
