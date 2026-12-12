using Apia.Memory;

namespace SocialNetwork.Tests.Backend;

/// <summary>Fresh memories that the given functions make.</summary>
public abstract class FreshMemoriesEnvelope(
    Func<IMemory> membership, Func<IMemory> socialGraph, Func<IMemory> discussion
)
    : IFreshMemories
{
    /// <summary>The fresh memories that answer as the ones given.</summary>
    public FreshMemoriesEnvelope(IFreshMemories inner) : this(inner.Membership, inner.SocialGraph, inner.Discussion) { }

    public IMemory Membership() => membership();

    public IMemory SocialGraph() => socialGraph();

    public IMemory Discussion() => discussion();
}
