namespace Apia.Memory.Branch;

/// <summary>A memorizing whose branches the given function makes.</summary>
public abstract class MemorizingEnvelope(Func<IBranch> inner) : IMemorizing
{
    /// <summary>The branches that answer as the ones given.</summary>
    public MemorizingEnvelope(IMemorizing inner) : this(inner.NewBranch) { }

    public IBranch NewBranch() => inner();
}
