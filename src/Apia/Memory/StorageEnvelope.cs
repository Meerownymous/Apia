using Apia.Identity;

namespace Apia.Memory;

/// <summary>Answers as the given <see cref="IStorage"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class StorageEnvelope : IStorage
{
    private readonly Func<IIdentities, IMemory> inner;

    /// <summary>Answers as the given lambda does.</summary>
    public StorageEnvelope(Func<IIdentities, IMemory> inner) => this.inner = inner;

    /// <summary>Answers as the one given.</summary>
    public StorageEnvelope(IStorage inner) : this(inner.Memory) { }

    public IMemory Memory(IIdentities identities) => inner(identities);
}
