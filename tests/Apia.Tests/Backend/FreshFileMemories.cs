using Apia.Memory.Blueprint;
using Apia.File;
using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Apia.Memory;
using Apia.Query;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>Memories in files, each under a directory of its own, their posts with the given features.</summary>
public sealed class FreshFileMemories(IFeature[] commonPostFeatures) : IFreshMemories
{
    /// <summary>Memories in files, each under a directory of its own.</summary>
    public FreshFileMemories() : this([])
    {
    }

    public IMemory Memory(IWarps warps) => Memory(warps, Contents());

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        ExampleMemory(
            warps,
            Contents(),
            new EmptyChangeStagingStores<IFileChangeSet>()
                .With(_ => store),
            commonPostFeatures
        );

    public IMemory Memory(IWarps warps, IContents contents) =>
        ExampleMemory(
            warps,
            contents,
            new EmptyChangeStagingStores<IFileChangeSet>(),
            commonPostFeatures
        );

    public IMemory Memory(IWarps warps, IFeature[] postFeatures) =>
        ExampleMemory(
            warps,
            Contents(),
            new EmptyChangeStagingStores<IFileChangeSet>(),
            PostFeatures(commonPostFeatures, postFeatures)
        );

    /// <summary>A memory of the example entities in a fresh directory, its posts with the features.</summary>
    private static IMemory ExampleMemory(
        IWarps warps,
        IContents contents,
        IChangeStagingStores<IFileChangeSet> changeStagingStores,
        IFeature[] postFeatures
    ) =>
        new DeterminismVerifyingMemory(
            new FileMemory(
                Fresh(),
                warps,
                changeStagingStores,
                new ExampleBlueprint(contents, postFeatures)
            )
        );

    private static IContents Contents() =>
        new FileContents(
            Fresh()
        );

    private static string Fresh() => Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");

    /// <summary>The given post features, behind each common one of a kind they lack.</summary>
    private static IFeature[] PostFeatures(IFeature[] common, IFeature[] given) =>
        // A feature of one kind twice would imprint the store of posts twice, and raise its count twice.
        [
            .. common.Where(feature => given.All(each => each.GetType() != feature.GetType())),
            .. given
        ];
}
