using Apia.Memory;

namespace Apia.Test.Shared.Backends;

/// <summary>Fresh memories made of a function.</summary>
public abstract class FreshMemoriesEnvelope(Func<IMemory> inner) : IFreshMemories
{
    public FreshMemoriesEnvelope(IFreshMemories inner) : this(inner.Memory) { }

    public IMemory Memory() => inner();
}
