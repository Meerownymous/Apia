using Apia.Identity;
using Apia.Indexes;
using Apia.Memory.Blobs;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;

namespace Apia.Memory.Blueprint;

/// <summary>Several features as one, added one after the other.</summary>
public sealed class JoinedFeature(params IFeature[] given) : IFeature
{
    public IIdentities Identities<T>() =>
        new JoinedIdentities(
            given.Select(each => each.Identities<T>())
                .ToArray()
        );

    public IIndexes Indexes<T>() =>
        new JoinedIndexes(
            given.Select(each => each.Indexes<T>())
                .ToArray()
        );

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents) =>
        given.Aggregate(memory, (imprinted, each) => each.Imprinted<T>(identities, imprinted, contents));

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) =>
        given.Length == 0
            ? store
            : ImprintedInOrder(
                given[^1],
                new JoinedFeature(given[..^1]),
                store,
                reads,
                counts
            );

    private static IStore<T> ImprintedInOrder<T>(
        IFeature lastFeature, IFeature featuresAhead, IStore<T> store, ICountedReads reads, ICommitCounts counts
    ) =>
        lastFeature.Imprinted(
            featuresAhead.Imprinted(store, reads, counts),
            new ImprintedCountedReads(reads, featuresAhead, counts),
            counts
        );
}
