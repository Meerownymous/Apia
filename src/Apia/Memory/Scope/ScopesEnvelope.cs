using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Scopes that behave as the given ones.</summary>
public abstract class ScopesEnvelope(IScopes inner) : IScopes
{
    /// <summary>Several scopes as one.</summary>
    // The first that covers an entity decides.
    // A scope for blobs themselves goes ahead of one taken from their details.
    public ScopesEnvelope(params IScopes[] scopes)
        : this(
            new JoinedScopes(scopes)
        )
    {
    }

    public OneOf<IScope<T>, None> Scope<T>() => inner.Scope<T>();
}
