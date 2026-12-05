using Apia.Composition;
using Apia.File;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Identity;

namespace Apia.Tests.Backend;

/// <summary>The file backend, each memory under a directory of its own.</summary>
public sealed class FileMemories : ITheoryMemories
{
    public IMemory Memory(IWarps warps)
        => new FileMemory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
            new ExampleIdentities(),
            warps);

    public IMemory Memory<T>(IWarps warps, IStore<T> store)
        => new FileMemory(
            Path.Combine(Path.GetTempPath(), $"apia-{Guid.NewGuid():N}"),
            new ExampleIdentities(),
            warps,
            new EmptyStores<IPublication>().With(_ => store));
}
