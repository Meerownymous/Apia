using Apia.Identity;
using Apia.Memory;

namespace Apia.Tests.Backend;

/// <summary>Identified memories that answer as the lambda or the memories given; a class that is a composition of them wears this envelope.</summary>
public abstract class IdentifiedMemoriesEnvelope : IIdentifiedMemories
{
    private readonly Func<IIdentities[], IMemory> inner;

    /// <summary>The identified memories that answer as the given lambda does.</summary>
    public IdentifiedMemoriesEnvelope(Func<IIdentities[], IMemory> inner) => this.inner = inner;

    /// <summary>The identified memories that answer as the ones given.</summary>
    public IdentifiedMemoriesEnvelope(IIdentifiedMemories inner) : this(inner.Memory) { }

    public IMemory Memory(params IIdentities[] identities) => inner(identities);
}
