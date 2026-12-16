using Apia.Memory.Blueprint;
using Apia.File;
using Apia.Identity;
using Apia.Memory.Blobs;
using Apia.Memory.Store;
using Apia.Memory;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>Memories in files, each under a directory of its own, posts kept by a store of their own in a folder beside.</summary>
public sealed class PostStoreFileMemories : IFreshMemories
{
    public IMemory Memory(IWarps warps) => Memory(warps, Contents());

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        ExampleMemory(Fresh(), warps, Contents(), posts => posts.With(_ => store), []);

    public IMemory Memory(IWarps warps, IContents contents) =>
        ExampleMemory(Fresh(), warps, contents, posts => posts, []);

    public IMemory Memory(IWarps warps, IFeature[] postFeatures) => ExampleMemory(Fresh(), warps, Contents(), posts => posts, postFeatures);

    /// <summary>A memory under the directory, its added stores made of the post store and its stores decorated.</summary>
    private static IMemory ExampleMemory(
        string directory,
        IWarps warps,
        IContents contents,
        Func<IChangeStagingStores<IFileChangeSet>, IChangeStagingStores<IFileChangeSet>> postStoreAsStores,
        IFeature[] postFeatures
    ) =>
        new DeterminismVerifyingMemory(
            new FileMemory(
                directory,
                warps,
                postStoreAsStores(
                    PostStore(directory)
                ),
                new ExampleBlueprint(contents, postFeatures)
            )
        );

    private static IContents Contents() =>
        new FileContents(
            Fresh()
        );

    private static string Fresh() => Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");

    private static IChangeStagingStores<IFileChangeSet> PostStore(string directory) =>
        WithPostStore(
            Path.Combine(directory, "posts"),
            new EmptyChangeStagingStores<IFileChangeSet>()
        );

    /// <summary>The given change staging stores, extended by a file store of posts in their own folder, read beside each other.</summary>
    private static IChangeStagingStores<IFileChangeSet> WithPostStore(string folder, IChangeStagingStores<IFileChangeSet> changeStagingStores) =>
        changeStagingStores.With(changeSet =>
            new FileStore<Post>(
                new IdVerifyingIdentity<Post>(new ExampleIdentities()),
                changeSet,
                new SharedDirectoryGuard(folder, ".posts.readers"),
                new IndexedEntityFiles<Post>(folder, new SystemTextEntityJson<Post>())
            )
        );
}
