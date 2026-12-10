using OneOf;

namespace Apia.Scope;

/// <summary>Scopes that cover no type.</summary>
public sealed class EmptyScopes : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>() => new None(typeof(T));

    public bool Covers(Type entityType) => false;
}
