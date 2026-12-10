using Apia.Memory.Blobs;
using Apia.Composition;
using Apia.File;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>Memories in files, each under a directory of its own.</summary>
public sealed class FreshFileMemories : IFreshMemories
{
    public IMemory Memory(IWarps warps) => Memory(warps, Contents());

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        Composed(
            warps,
            Contents(),
            new EmptyTargetedStores<IStagedFiles>()
                .With(_ => store)
        );

    public IMemory Memory(IWarps warps, IContents contents) =>
        Composed(
            warps,
            contents,
            new EmptyTargetedStores<IStagedFiles>()
        );

    private static IMemory Composed(IWarps warps, IContents contents, ITargetedStores<IStagedFiles> stores) =>
        new FileMemory(
            Fresh(),
            warps,
            stores,
            new ExampleBlueprints(contents)
        );

    private static IContents Contents() =>
        new FileContents(
            Fresh()
        );

    private static string Fresh() => Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
}
