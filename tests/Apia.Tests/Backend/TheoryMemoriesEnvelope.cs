using Apia.Blobs;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Query;

namespace Apia.Tests.Backend;

/// <summary>Theory memories that answer as the ones given.</summary>
public abstract class TheoryMemoriesEnvelope(ITheoryMemories inner) : ITheoryMemories
{
    public IMemory Memory(IWarps warps) => inner.Memory(warps);

    public IMemory Memory<T>(IWarps warps, IStore<T> store) => inner.Memory(warps, store);

    public IMemory Memory(IWarps warps, IContents contents) => inner.Memory(warps, contents);
}
