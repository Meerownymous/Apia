namespace Apia.Memory.Branch;

/// <summary>A memorizing whose branches the given function makes.</summary>
public abstract class MemorizingEnvelope(Func<IBranch> inner) : IMemorizing
{
    /// <summary>A memorizing that behaves as the given one.</summary>
    public MemorizingEnvelope(IMemorizing inner) : this(inner.NewBranch) { }

    public IBranch NewBranch() => inner();
}
