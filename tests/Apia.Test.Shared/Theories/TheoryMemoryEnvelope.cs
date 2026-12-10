using Apia.Composition;
using Apia.Memory;

namespace Apia.Test.Shared.Theories;

/// <summary>A theory memory that answers as the given lambda or the given theory memory does.</summary>
public abstract class TheoryMemoryEnvelope(Func<IBlueprints[], IMemory> inner) : ITheoryMemory
{
    /// <summary>The theory memory that answers as the one given.</summary>
    public TheoryMemoryEnvelope(ITheoryMemory inner) : this(inner.Memory) { }

    public IMemory Memory(params IBlueprints[] types) => inner(types);
}
