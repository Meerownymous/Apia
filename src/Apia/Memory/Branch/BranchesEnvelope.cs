namespace Apia.Memory.Branch;

/// <summary>Answers as the given <see cref="IBranches"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class BranchesEnvelope : IBranches
{
    private readonly Func<IBranch> inner;

    /// <summary>Answers as the given lambda does.</summary>
    public BranchesEnvelope(Func<IBranch> inner) => this.inner = inner;

    /// <summary>Answers as the one given.</summary>
    public BranchesEnvelope(IBranches inner) : this(inner.Branch) { }

    public IBranch Branch() => inner();
}
