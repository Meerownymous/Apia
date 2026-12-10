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
public sealed class FreshFileMemoriesWithPostStore : IFreshMemories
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
        Func<ITargetedStores<IStagedFiles>, ITargetedStores<IStagedFiles>> storesAsExtendedStores
    ) =>
        new FileMemory(
            directory,
            warps,
            storesAsExtendedStores(
                PostStore(directory)
            ),
            new ExampleBlueprint(contents)
        );

    private static IContents Contents() =>
        new FileContents(
            Fresh()
        );

    private static string Fresh() => Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");

    private static ITargetedStores<IStagedFiles> PostStore(string directory) =>
        WithPostStore(
            Path.Combine(directory, "posts"),
            new EmptyTargetedStores<IStagedFiles>()
        );

    /// <summary>The given stores, extended by a file store of posts in their own folder, read beside each other.</summary>
    private static ITargetedStores<IStagedFiles> WithPostStore(string folder, ITargetedStores<IStagedFiles> stores) =>
        stores.With(staged =>
            new FileStore<Post>(
                new IdVerifyingIdentity<Post>(new ExampleIdentities()),
                staged,
                new SharedDirectoryGuard(folder, ".posts.readers"),
                new IndexedEntityFiles<Post>(folder, new SystemTextEntityJson<Post>())
            )
        );
}
