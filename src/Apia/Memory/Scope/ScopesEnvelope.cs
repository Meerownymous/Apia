using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Scopes that answer as the ones given.</summary>
public abstract class ScopesEnvelope(IScopes inner) : IScopes
{
    /// <summary>The given scopes as one, where the first that covers an entity decides.</summary>
    public ScopesEnvelope(params IScopes[] scopes)
        : this(
            new JoinedScopes(scopes)
        )
    {
    }

    public OneOf<IScope<T>, None> Scope<T>() => inner.Scope<T>();
}
