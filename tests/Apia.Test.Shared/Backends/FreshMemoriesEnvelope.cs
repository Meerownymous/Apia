using Apia.Memory;

namespace Apia.Test.Shared.Backends;

/// <summary>Fresh memories made by the given function.</summary>
public abstract class FreshMemoriesEnvelope(Func<IMemory> inner) : IFreshMemories
{
    /// <summary>The fresh memories that behave as the given ones.</summary>
    public FreshMemoriesEnvelope(IFreshMemories inner) : this(inner.Memory) { }

    public IMemory Memory() => inner();
}
