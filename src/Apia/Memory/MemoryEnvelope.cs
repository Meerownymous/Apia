using Apia.Memory.Branch;

namespace Apia.Memory;

/// <summary>A memory that answers as the given one, or as the given recall and branches.</summary>
public abstract class MemoryEnvelope : IMemory
{
    private readonly Func<IRecall> recall;
    private readonly Func<IBranches> branches;

    /// <summary>The memory that answers as the one given.</summary>
    public MemoryEnvelope(IMemory inner) : this(inner.Recall, inner.Branches) { }

    /// <summary>The memory that answers as the one the given function composes, once, when it is first asked.</summary>
    public MemoryEnvelope(Func<IMemory> inner)
        : this(
            new Lazy<IMemory>(inner)
        )
    {
    }

    /// <summary>The memory whose recall and branches the given functions state on every call.</summary>
    public MemoryEnvelope(Func<IRecall> recall, Func<IBranches> branches)
    {
        this.recall = recall;
        this.branches = branches;
    }

    private MemoryEnvelope(Lazy<IMemory> inner)
        : this(
            () => inner.Value.Recall(),
            () => inner.Value.Branches()
        )
    {
    }

    public IRecall Recall() => recall();

    public IBranches Branches() => branches();
}
