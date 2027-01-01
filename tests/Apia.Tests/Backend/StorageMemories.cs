using Apia.Memory;
using Apia.Memory.Blobs;
using Apia.Memory.Blueprint;
using Apia.Memory.Store;
using Apia.Query;
using Apia.Tests.Storages;

namespace Apia.Tests.Backend;

/// <summary>Fresh memories that keep raw data in a storage.</summary>
public sealed class StorageMemories(IFreshMemories inner, IStorage storage) : IFreshMemories
{
    public IMemory Memory(IWarps warps) =>
        inner.Memory(
            warps,
            storage.Contents()
        );

    public IMemory Memory<T>(IWarps warps, IStore<T> store) => inner.Memory(warps, store);

    public IMemory Memory(IWarps warps, IContents contents) => inner.Memory(warps, contents);

    public IMemory Memory(IWarps warps, IFeature[] postFeatures) => inner.Memory(warps, postFeatures);
}
