using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;

namespace Apia.Memory.Blueprint;

/// <summary>Several blueprints as one.</summary>
// If two blueprints contain the same entity, the later one provides its id.
public sealed class JoinedBlueprint(params IBlueprint[] given) : IBlueprint
{
    private readonly Lazy<IFeature> feature = new(() =>
        new JoinedFeature(
            given.Select(each => new BlueprintFeature(each))
                .ToArray<IFeature>()
        )
    );

    public IIdentities Identities() =>
        new JoinedIdentities(
            given.Select(each => each.Identities())
                .ToArray()
        );

    public IIndexes Indexes() =>
        new JoinedIndexes(
            given.Select(each => each.Indexes())
                .ToArray()
        );

    public IMemory Imprinted(IMemory memory, IContents contents) =>
        given.Aggregate(memory, (imprinted, each) => each.Imprinted(imprinted, contents));

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) =>
        feature.Value
            .Imprinted(store, reads, counts);
}
