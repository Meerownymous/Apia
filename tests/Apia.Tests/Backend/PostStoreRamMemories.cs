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

/// <summary>Memories in this process, with an added store for posts.</summary>
public sealed class PostStoreRamMemories : IFreshMemories
{
    public IMemory Memory(IWarps warps) => Memory(warps, Array.Empty<IFeature>());

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        ExampleMemory(
            warps,
            new BlobFeature(),
            new JoinedChangeStagingStores<IWritingChangeSet>(
                PostStore(),
                new AsChangeStagingStores<IWritingChangeSet, T>(_ => store)
            ),
            []
        );

    public IMemory Memory(IWarps warps, IContents contents) => ExampleMemory(warps, new BlobFeature(contents), PostStore(), []);

    public IMemory Memory(IWarps warps, IFeature[] postFeatures) => ExampleMemory(warps, new BlobFeature(), PostStore(), postFeatures);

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

    private static IChangeStagingStores<IWritingChangeSet> PostStore() =>
        new AsChangeStagingStores<IWritingChangeSet, Post>(changeSet =>
            new RamStore<Post>(
                new IdVerifyingIdentity<Post>(new ExampleIdentities()),
                changeSet
            )
        );
}
