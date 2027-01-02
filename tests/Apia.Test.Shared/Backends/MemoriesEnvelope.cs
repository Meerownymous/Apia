using Apia.Memory;

namespace Apia.Test.Shared.Backends;

/// <summary>Memories made of a function.</summary>
public abstract class MemoriesEnvelope(Func<IMemory> inner) : IMemories
{
    public MemoriesEnvelope(IMemories inner) : this(inner.Memory) { }

    public IMemory Memory() => inner();
}
