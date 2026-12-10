using OneOf;

namespace Apia.Scope;

/// <summary>Answers as the given <see cref="IScopes"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class ScopesEnvelope(IScopes inner) : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>() => inner.Scope<T>();

    public bool Covers(Type entityType) => inner.Covers(entityType);
}
