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
    public IMemory Memory(IWarps warps) => new FileMemory(Fresh(), new ExampleIdentities(), warps, new ExampleBlobs());

    public IMemory Memory<T>(IWarps warps, IStore<T> store) =>
        new FileMemory(
            Fresh(),
            new ExampleIdentities(),
            warps,
            new ExampleBlobs(),
            new EmptyStores<IPublication>()
                .With(_ => store)
        );

    public IMemory Memory(IWarps warps, IContents contents) =>
        new FileMemory(
            Fresh(),
            new ExampleIdentities(),
            warps,
            new ExampleBlobs(),
            contents,
            new EmptyStores<IPublication>()
        );

    private static string Fresh() => Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}");
}
