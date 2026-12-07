using Apia.Memory.Branch;
using Apia.Query;

namespace Apia.Memory;

/// <summary>
/// Envelope for Memory
/// </summary>
public abstract class MemoryEnvelope : IMemory
{
    private readonly IMemory inner;

    /// <summary>The memory that answers as the one given.</summary>
    public MemoryEnvelope(IMemory inner) => this.inner = inner;

    public IRecall Recall() => inner.Recall();

    public IBranches Branches() => inner.Branches();
}
