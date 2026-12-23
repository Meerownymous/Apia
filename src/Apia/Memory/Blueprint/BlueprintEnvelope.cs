using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Apia.Memory.Branch.Counts;

namespace Apia.Memory.Blueprint;

/// <summary>A blueprint that answers as the one given.</summary>
public abstract class BlueprintEnvelope(IBlueprint inner) : IBlueprint
{
    /// <summary>The given blueprints as one.</summary>
    public BlueprintEnvelope(params IBlueprint[] inner)
        : this(
            new JoinedBlueprint(inner)
        )
    {
    }

    public IIdentities Identities() => inner.Identities();

    public IIndexes Indexes() => inner.Indexes();

    public IMemory Imprinted(IMemory memory, IContents contents) => inner.Imprinted(memory, contents);

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) =>
        inner.Imprinted(store, reads, counts);
}
