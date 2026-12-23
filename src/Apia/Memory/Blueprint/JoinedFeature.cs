using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Branch.Counts;
using Apia.Memory.Store;

namespace Apia.Memory.Blueprint;

/// <summary>The given features as one, each imprinted over those ahead of it.</summary>
public sealed class JoinedFeature(params IFeature[] given) : IFeature
{
    public IIdentities Identities<T>() =>
        new JoinedIdentities(
            given.Select(each => each.Identities<T>())
                .ToArray()
        );

    public IMemory Imprinted<T>(IIdentities identities, IMemory memory, IContents contents) =>
        given.Aggregate(memory, (imprinted, each) => each.Imprinted<T>(identities, imprinted, contents));

    public IStore<T> Imprinted<T>(IStore<T> store, ICountedReads reads, ICommitCounts counts) =>
        given.Length == 0
            ? store
            : Imprinted(
                given[^1],
                new JoinedFeature(given[..^1]),
                store,
                reads,
                counts
            );

    /// <summary>The store imprinted with the features ahead and then the last, which reads through those ahead too.</summary>
    private static IStore<T> Imprinted<T>(
        IFeature lastFeature, IFeature featuresAhead, IStore<T> store, ICountedReads reads, ICommitCounts counts
    ) =>
        lastFeature.Imprinted(
            featuresAhead.Imprinted(store, reads, counts),
            new ImprintedCountedReads(reads, featuresAhead, counts),
            counts
        );
}
