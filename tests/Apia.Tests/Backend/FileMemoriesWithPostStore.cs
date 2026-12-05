using Apia.Composition;
using Apia.File;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Entities;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>The file backend, its posts kept by a store of their own in a folder beside the files File gives every other type.</summary>
public sealed class FileMemoriesWithPostStore : ITheoryMemories
{
    public IMemory Memory(IWarps warps) => Composed(Fresh(), warps, posts => posts);

    public IMemory Memory<T>(IWarps warps, IStore<T> store)
        => Composed(Fresh(), warps, posts => posts.With(_ => store));

    /// <summary>A memory under the directory, its post store extended as given.</summary>
    private static IMemory Composed(
        string directory,
        IWarps warps,
        Func<IStoresIn<IPublication>, IStoresIn<IPublication>> extended)
        => new FileMemory(directory, new ExampleIdentities(), warps, extended(PostStore(directory)));

    private static string Fresh() => Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");

    private static IStoresIn<IPublication> PostStore(string directory)
        => new EmptyStores<IPublication>()
            .With(publication => new FileStore<Post>(
                new GivenIdentity<Post>(new ExampleIdentities()),
                publication,
                new SharedDirectoryGuard(Path.Combine(directory, "posts"), ".apia.visible"),
                new IndexedEntityFile<Post>(Path.Combine(directory, "posts"), new EntityJson<Post>())));
}
