using Apia.Memory.Scope;
using Apia.Memory.Branch;

namespace Apia.Memory;

/// <summary>Memory made of functions.</summary>
public abstract class MemoryEnvelope(
    Func<IRecall> recall,
    Func<IMemorizing> memorizing,
    Func<IScopes, IMemory> scopesAsMemory
) : IMemory
{
    /// <summary>Memory that limits recall and memorizing itself when scoped.</summary>
    public MemoryEnvelope(Func<IRecall> recall, Func<IMemorizing> memorizing)
        : this(
            recall,
            memorizing,
            scopes => new UnwarpedScopedMemory(recall, memorizing, scopes)
        )
    {
    }

    /// <summary>Memory that behaves as the given one.</summary>
    public MemoryEnvelope(IMemory inner) : this(inner.Recall, inner.Memorizing, inner.Scoped) { }

    /// <summary>Memory, composed by the function on first use.</summary>
    public MemoryEnvelope(Func<IMemory> inner)
        : this(
            new Lazy<IMemory>(inner)
        )
    {
    }

    private MemoryEnvelope(Lazy<IMemory> inner)
        : this(
            () => inner.Value.Recall(),
            () => inner.Value.Memorizing(),
            scopes => inner.Value.Scoped(scopes)
        )
    {
    }

    public IRecall Recall() => recall();

    public IMemorizing Memorizing() => memorizing();

    public IMemory Scoped(IScopes scopes) => scopesAsMemory(scopes);

    /// <summary>Memory whose recall and memorizing are limited by the scopes.</summary>
    private sealed class UnwarpedScopedMemory(Func<IRecall> recall, Func<IMemorizing> memorizing, IScopes scopes)
        : MemoryEnvelope(
            () => new ScopedRecall(recall(), scopes),
            () => new ScopedMemorizing(memorizing(), scopes)
        );
}
