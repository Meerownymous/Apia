using Apia.Memory.Blobs;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Query;

namespace Apia.Tests.Backend;

/// <summary>Fresh memories that answer as the ones given.</summary>
public abstract class FreshMemoriesEnvelope(IFreshMemories inner) : IFreshMemories
{
    public IMemory Memory(IWarps warps) => inner.Memory(warps);

    public IMemory Memory<T>(IWarps warps, IStore<T> store) => inner.Memory(warps, store);

    public IMemory Memory(IWarps warps, IContents contents) => inner.Memory(warps, contents);
}
