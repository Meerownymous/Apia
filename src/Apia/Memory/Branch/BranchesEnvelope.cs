namespace Apia.Memory.Branch;

/// <summary>Branches that the given function makes.</summary>
public abstract class BranchesEnvelope(Func<IBranch> inner) : IBranches
{
    /// <summary>The branches that answer as the ones given.</summary>
    public BranchesEnvelope(IBranches inner) : this(inner.Branch) { }

    public IBranch Branch() => inner();
}
