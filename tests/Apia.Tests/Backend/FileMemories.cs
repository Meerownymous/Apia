using Apia.Blobs;
using Apia.Composition;
using Apia.File;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Blobs;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>The file backend, each memory under a directory of its own.</summary>
public sealed class FileMemories : ITheoryMemories
{
    public IMemory Memory(IWarps warps) => Memory(warps, Contents());

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        Composed(
            warps,
            Contents(),
            new EmptyStores<IStagedFiles>()
                .With(_ => store)
        );

    public IMemory Memory(IWarps warps, IContents contents) =>
        Composed(
            warps,
            contents,
            new EmptyStores<IStagedFiles>()
        );

    private static IMemory Composed(IWarps warps, IContents contents, IStoresPerCommit<IStagedFiles> stores) =>
        new ExampleBlobMemory(
            contents,
            warps,
            new FileMemory(
                Fresh(),
                new ExampleIdentities(),
                warps,
                stores
            )
        );

    private static IContents Contents() =>
        new FileContents(
            Fresh()
        );

    private static string Fresh() => Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
}
