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

/// <summary>Memories in files, each in a new directory, with an added store for posts.</summary>
// The added store has a folder of its own.
public sealed class PostStoreFileMemories : IFreshMemories
{
    public IMemory Memory(IWarps warps) => Memory(warps, Array.Empty<IFeature>());

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        ExampleMemory(
            Fresh(),
            warps,
            new BlobFeature(),
            posts =>
                new JoinedChangeStagingStores<IFileChangeSet>(
                    posts,
                    new AsChangeStagingStores<IFileChangeSet, T>(_ => store)
                ),
            []
        );

    public IMemory Memory(IWarps warps, IContents contents) =>
        ExampleMemory(Fresh(), warps, new BlobFeature(contents), posts => posts, []);

    public IMemory Memory(IWarps warps, IFeature[] postFeatures) => ExampleMemory(Fresh(), warps, new BlobFeature(), posts => posts, postFeatures);

    /// <summary>Memory in this directory, whose added stores the function makes from the post store.</summary>
    private static IMemory ExampleMemory(
        string directory,
        IWarps warps,
        IFeature blobs,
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
                new ExampleBlueprint(blobs, postFeatures)
            )
        );

    private static string Fresh() => Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");

    private static IChangeStagingStores<IFileChangeSet> PostStore(string directory) =>
        new AsChangeStagingStores<IFileChangeSet, Post>(changeSet =>
            new FileStore<Post>(
                new IdVerifyingIdentity<Post>(new ExampleIdentities()),
                changeSet,
                new SharedDirectoryGuard(
                    Path.Combine(directory, "posts"),
                    ".posts.readers"
                ),
                new IndexedEntityFiles<Post>(
                    Path.Combine(directory, "posts"),
                    new SystemTextEntityJson<Post>()
                )
            )
        );
}
