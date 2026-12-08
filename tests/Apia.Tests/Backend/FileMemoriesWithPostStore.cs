using Apia.Blobs;
using Apia.Composition;
using Apia.File;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Blobs;
using Apia.Tests.Entities;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>The file backend, its posts kept by a store of their own in a folder beside the files File gives every other type.</summary>
public sealed class FileMemoriesWithPostStore : ITheoryMemories
{
    public IMemory Memory(IWarps warps) => Composed(Fresh(), warps, posts => posts);

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        Composed(Fresh(), warps, posts => posts.With(_ => store));

    public IMemory Memory(IWarps warps, IContents contents) => Composed(Fresh(), warps, contents);

    /// <summary>A memory under the directory, its post store extended as given.</summary>
    private static IMemory Composed(
        string directory,
        IWarps warps,
        Func<IStoresPerCommit<IPublication>, IStoresPerCommit<IPublication>> extended
    ) =>
        new FileMemory(
            directory,
            new ExampleIdentities(),
            warps,
            new ExampleBlobs(),
            extended(
                PostStore(directory)
            )
        );

    /// <summary>A memory under the directory with its post store, keeping raw data in the given contents.</summary>
    private static IMemory Composed(string directory, IWarps warps, IContents contents) =>
        new FileMemory(
            directory,
            new ExampleIdentities(),
            warps,
            new ExampleBlobs(),
            contents,
            PostStore(directory)
        );

    private static string Fresh() => Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");

    private static IStoresPerCommit<IPublication> PostStore(string directory) =>
        PostStore(
            Path.Combine(directory, "posts"),
            new EmptyStores<IPublication>()
        );

    /// <summary>The given stores, extended by a file store of posts in their own folder, read beside each other.</summary>
    private static IStoresPerCommit<IPublication> PostStore(string folder, IStoresPerCommit<IPublication> stores) =>
        stores.With(publication =>
            new FileStore<Post>(
                new GivenIdentity<Post>(new ExampleIdentities()),
                publication,
                new SharedDirectoryGuard(folder, ".posts.readers"),
                new IndexedEntityFile<Post>(folder, new EntityJson<Post>())
            )
        );
}
