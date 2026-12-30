namespace Apia.Memory.Branch;

/// <summary>Memorizing whose branches are made by a function.</summary>
public abstract class MemorizingEnvelope(Func<IBranch> inner) : IMemorizing
{
    /// <summary>Memorizing that behaves like the given one.</summary>
    public MemorizingEnvelope(IMemorizing inner) : this(inner.NewBranch) { }

    public IBranch NewBranch() => inner();
}
