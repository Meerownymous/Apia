using Apia.File;
using Apia.Memory.Blobs;
using Apia.Memory.Determinism;
using Apia.Memory.Store;
using Apia.Memory;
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
            new EmptyChangeStagingStores<IFileChangeSet>()
                .With(_ => store)
        );

    public IMemory Memory(IWarps warps, IContents contents) =>
        Composed(
            warps,
            contents,
            new EmptyChangeStagingStores<IFileChangeSet>()
        );

    private static IMemory Composed(IWarps warps, IContents contents, IChangeStagingStores<IFileChangeSet> changeStagingStores) =>
        new FileMemory(
            Fresh(),
            warps,
            changeStagingStores,
            new DeterminismVerifyingBlueprint(
                new ExampleBlueprint(contents)
            )
        );

    private static IContents Contents() =>
        new FileContents(
            Fresh()
        );

    private static string Fresh() => Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
}
