using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Scopes that answer as the ones given.</summary>
public abstract class ScopesEnvelope(IScopes inner) : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>() => inner.Scope<T>();

    public bool Covers(Type entityType) => inner.Covers(entityType);
}
