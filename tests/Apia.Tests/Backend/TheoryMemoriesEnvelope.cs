using Apia.Blobs;
using Apia.Memory;
using Apia.Memory.Store;
using Apia.Query;

namespace Apia.Tests.Backend;

/// <summary>
/// Envelope for TheoryMemories
/// </summary>
public abstract class TheoryMemoriesEnvelope : ITheoryMemories
{
    private readonly ITheoryMemories inner;

    /// <summary>The theory memories that answer as the ones given.</summary>
    public TheoryMemoriesEnvelope(ITheoryMemories inner) => this.inner = inner;

    public IMemory Memory(IWarps warps) => inner.Memory(warps);

    public IMemory Memory<T>(IWarps warps, IStore<T> store) => inner.Memory(warps, store);

    public IMemory Memory(IWarps warps, IContents contents) => inner.Memory(warps, contents);
}
