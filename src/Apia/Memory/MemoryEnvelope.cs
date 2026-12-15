using Apia.Memory.Branch;

namespace Apia.Memory;

/// <summary>A memory of the given recall and branches.</summary>
public abstract class MemoryEnvelope(Func<IRecall> recall, Func<IMemorizing> memorizing) : IMemory
{
    /// <summary>The memory that answers as the one given.</summary>
    public MemoryEnvelope(IMemory inner) : this(inner.Recall, inner.Memorizing) { }

    /// <summary>A memory that the given function composes on first use.</summary>
    public MemoryEnvelope(Func<IMemory> inner)
        : this(
            new Lazy<IMemory>(inner)
        )
    {
    }

    private MemoryEnvelope(Lazy<IMemory> inner)
        : this(
            () => inner.Value.Recall(),
            () => inner.Value.Memorizing()
        )
    {
    }

    public IRecall Recall() => recall();

    public IMemorizing Memorizing() => memorizing();
}
