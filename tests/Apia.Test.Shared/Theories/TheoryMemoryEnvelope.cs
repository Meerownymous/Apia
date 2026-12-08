using Apia.Identity;
using Apia.Memory;

namespace Apia.Test.Shared.Theories;

/// <summary>A theory memory that answers as the given lambda or the given theory memory does.</summary>
public abstract class TheoryMemoryEnvelope : ITheoryMemory
{
    private readonly Func<IIdentities[], IMemory> inner;

    /// <summary>The theory memory that answers as the given lambda does.</summary>
    public TheoryMemoryEnvelope(Func<IIdentities[], IMemory> inner) => this.inner = inner;

    /// <summary>The theory memory that answers as the one given.</summary>
    public TheoryMemoryEnvelope(ITheoryMemory inner) : this(inner.Memory) { }

    public IMemory Memory(params IIdentities[] identities) => inner(identities);
}
