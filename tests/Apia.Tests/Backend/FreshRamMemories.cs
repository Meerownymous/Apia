using Apia.Memory.Blueprint;
using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Apia.Memory;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>Memories in the process, their posts with the given features.</summary>
public sealed class FreshRamMemories(IFeature[] commonPostFeatures) : IFreshMemories
{
    /// <summary>Memories in the process.</summary>
    public FreshRamMemories() : this([])
    {
    }

    public IMemory Memory(IWarps warps) => Memory(warps, new RamContents());

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        ExampleMemory(
            warps,
            new RamContents(),
            new EmptyChangeStagingStores<IWritingChangeSet>()
                .With(_ => store),
            commonPostFeatures
        );

    public IMemory Memory(IWarps warps, IContents contents) =>
        ExampleMemory(
            warps,
            contents,
            new EmptyChangeStagingStores<IWritingChangeSet>(),
            commonPostFeatures
        );

    public IMemory Memory(IWarps warps, IFeature[] postFeatures) =>
        ExampleMemory(
            warps,
            new RamContents(),
            new EmptyChangeStagingStores<IWritingChangeSet>(),
            PostFeatures(commonPostFeatures, postFeatures)
        );

    /// <summary>A memory of the example entities in the process, its posts with the features.</summary>
    private static IMemory ExampleMemory(
        IWarps warps,
        IContents contents,
        IChangeStagingStores<IWritingChangeSet> changeStagingStores,
        IFeature[] postFeatures
    ) =>
        new DeterminismVerifyingMemory(
            new RamMemory(
                warps,
                changeStagingStores,
                new ExampleBlueprint(contents, postFeatures)
            )
        );

    /// <summary>The given post features, behind each common one of a kind they lack.</summary>
    private static IFeature[] PostFeatures(IFeature[] common, IFeature[] given) =>
        // A feature of one kind twice would imprint the store of posts twice, and raise its count twice.
        [
            .. common.Where(feature => given.All(each => each.GetType() != feature.GetType())),
            .. given
        ];
}
