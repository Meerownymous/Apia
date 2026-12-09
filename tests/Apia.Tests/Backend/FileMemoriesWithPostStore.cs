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
    public IMemory Memory(IWarps warps) => Memory(warps, Contents());

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        Composed(Fresh(), warps, Contents(), posts => posts.With(_ => store));

    public IMemory Memory(IWarps warps, IContents contents) => Composed(Fresh(), warps, contents, posts => posts);

    /// <summary>A memory under the directory, its post store extended as given, keeping raw data in the given contents.</summary>
    private static IMemory Composed(
        string directory,
        IWarps warps,
        IContents contents,
        Func<IStoresPerCommit<IStagedFiles>, IStoresPerCommit<IStagedFiles>> extended
    ) =>
        new ExampleBlobMemory(
            contents,
            warps,
            new FileMemory(
                directory,
                new ExampleIdentities(),
                warps,
                extended(
                    PostStore(directory)
                )
            )
        );

    private static IContents Contents() =>
        new FileContents(
            Fresh()
        );

    private static string Fresh() => Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");

    private static IStoresPerCommit<IStagedFiles> PostStore(string directory) =>
        PostStore(
            Path.Combine(directory, "posts"),
            new EmptyStores<IStagedFiles>()
        );

    /// <summary>The given stores, extended by a file store of posts in their own folder, read beside each other.</summary>
    private static IStoresPerCommit<IStagedFiles> PostStore(string folder, IStoresPerCommit<IStagedFiles> stores) =>
        stores.With(staged =>
            new FileStore<Post>(
                new GivenIdentity<Post>(new ExampleIdentities()),
                staged,
                new SharedDirectoryGuard(folder, ".posts.readers"),
                new IndexedEntityFile<Post>(folder, new EntityJson<Post>())
            )
        );
}
