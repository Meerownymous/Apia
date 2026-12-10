using Apia.Memory;

namespace Timelines.Tests.Backend;

/// <summary>Answers as the given <see cref="IFreshMemories"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class FreshMemoriesEnvelope(Func<IMemory> inner) : IFreshMemories
{
    /// <summary>Answers as the one given.</summary>
    public FreshMemoriesEnvelope(IFreshMemories inner) : this(inner.Memory) { }

    public IMemory Memory() => inner();
}
