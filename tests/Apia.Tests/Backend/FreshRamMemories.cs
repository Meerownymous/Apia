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

    public IMemory Memory(IWarps warps) => Memory(warps, Array.Empty<IFeature>());

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        ExampleMemory(
            warps,
            new BlobFeature(),
            new EmptyChangeStagingStores<IWritingChangeSet>()
                .With(_ => store),
            commonPostFeatures
        );

    public IMemory Memory(IWarps warps, IContents contents) =>
        ExampleMemory(
            warps,
            new BlobFeature(contents),
            new EmptyChangeStagingStores<IWritingChangeSet>(),
            commonPostFeatures
        );

    public IMemory Memory(IWarps warps, IFeature[] postFeatures) =>
        ExampleMemory(
            warps,
            new BlobFeature(),
            new EmptyChangeStagingStores<IWritingChangeSet>(),
            new JoinedFeatures(commonPostFeatures, postFeatures)
                .ToArray()
        );

    /// <summary>A memory of the example entities in the process, its posts with the features.</summary>
    private static IMemory ExampleMemory(
        IWarps warps,
        IFeature blobs,
        IChangeStagingStores<IWritingChangeSet> changeStagingStores,
        IFeature[] postFeatures
    ) =>
        new DeterminismVerifyingMemory(
            new RamMemory(
                warps,
                changeStagingStores,
                new ExampleBlueprint(blobs, postFeatures)
            )
        );
}
