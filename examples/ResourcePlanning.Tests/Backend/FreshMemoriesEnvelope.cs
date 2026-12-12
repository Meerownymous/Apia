using Apia.Memory;

namespace ResourcePlanning.Tests.Backend;

/// <summary>Fresh memories that the given function makes.</summary>
public abstract class FreshMemoriesEnvelope(Func<IMemory> inner) : IFreshMemories
{
    /// <summary>The fresh memories that answer as the ones given.</summary>
    public FreshMemoriesEnvelope(IFreshMemories inner) : this(inner.Memory) { }

    public IMemory Memory() => inner();
}
