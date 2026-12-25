namespace Apia.Memory.Branch;

/// <summary>Memorizing whose branches a function makes.</summary>
public abstract class MemorizingEnvelope(Func<IBranch> inner) : IMemorizing
{
    /// <summary>Memorizing that behaves as the given one.</summary>
    public MemorizingEnvelope(IMemorizing inner) : this(inner.NewBranch) { }

    public IBranch NewBranch() => inner();
}
