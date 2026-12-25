using Apia.Memory.Blueprint;
using Apia.Memory.Blobs;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Query;

namespace Apia.Tests.Backend;

/// <summary>Fresh memories that behave as the given ones.</summary>
public abstract class FreshMemoriesEnvelope(IFreshMemories inner) : IFreshMemories
{
    public IMemory Memory(IWarps warps) => inner.Memory(warps);

    public IMemory Memory<T>(IWarps warps, IStore<T> store) => inner.Memory(warps, store);

    public IMemory Memory(IWarps warps, IContents contents) => inner.Memory(warps, contents);

    public IMemory Memory(IWarps warps, IFeature[] postFeatures) => inner.Memory(warps, postFeatures);
}
