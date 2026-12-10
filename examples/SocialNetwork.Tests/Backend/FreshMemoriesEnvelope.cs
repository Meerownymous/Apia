using Apia.Memory;

namespace SocialNetwork.Tests.Backend;

/// <summary>Fresh memories that the given functions make.</summary>
public abstract class FreshMemoriesEnvelope(
    Func<IMemory> membership, Func<IMemory> socialGraph, Func<IMemory> content
)
    : IFreshMemories
{
    /// <summary>The fresh memories that answer as the ones given.</summary>
    public FreshMemoriesEnvelope(IFreshMemories inner) : this(inner.Membership, inner.SocialGraph, inner.Content) { }

    public IMemory Membership() => membership();

    public IMemory SocialGraph() => socialGraph();

    public IMemory Content() => content();
}
