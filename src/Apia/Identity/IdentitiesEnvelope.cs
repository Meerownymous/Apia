using OneOf;

namespace Apia.Identity;

/// <summary>Identities that the given function makes on first use.</summary>
public abstract class IdentitiesEnvelope(Func<IIdentities> inner) : IIdentities
{
    private readonly Lazy<IIdentities> inner = new(inner);

    /// <summary>The identities that answer as the ones given.</summary>
    public IdentitiesEnvelope(IIdentities inner) : this(() => inner) { }

    public OneOf<EntityId<T>, None> Identity<T>() => inner.Value.Identity<T>();
}
