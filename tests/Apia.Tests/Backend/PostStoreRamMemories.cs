using Apia.Memory.Blueprint;
using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Apia.Memory;
using Apia.Query;
using Apia.Ram;
using Apia.Tests.Entities;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>Memories in the process, posts kept by a store of their own.</summary>
public sealed class PostStoreRamMemories : IFreshMemories
{
    public IMemory Memory(IWarps warps) => Memory(warps, new RamContents());

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        ExampleMemory(
            warps,
            new RamContents(),
            PostStore()
                .With(_ => store),
            []
        );

    public IMemory Memory(IWarps warps, IContents contents) => ExampleMemory(warps, contents, PostStore(), []);

    public IMemory Memory(IWarps warps, IFeature[] postFeatures) => ExampleMemory(warps, new RamContents(), PostStore(), postFeatures);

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

    private static IChangeStagingStores<IWritingChangeSet> PostStore() =>
        new EmptyChangeStagingStores<IWritingChangeSet>()
            .With(changeSet =>
                new RamStore<Post>(
                    new IdVerifyingIdentity<Post>(new ExampleIdentities()),
                    changeSet
                )
            );
}
