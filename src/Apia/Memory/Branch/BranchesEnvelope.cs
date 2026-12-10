namespace Apia.Memory.Branch;

/// <summary>Answers as the given <see cref="IBranches"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class BranchesEnvelope(Func<IBranch> inner) : IBranches
{
    /// <summary>Answers as the one given.</summary>
    public BranchesEnvelope(IBranches inner) : this(inner.Branch) { }

    public IBranch Branch() => inner();
}
