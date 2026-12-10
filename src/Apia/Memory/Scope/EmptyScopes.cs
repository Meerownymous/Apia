using OneOf;

namespace Apia.Memory.Scope;

/// <summary>Scopes that cover nothing.</summary>
public sealed class EmptyScopes : IScopes
{
    public OneOf<IScope<T>, None> Scope<T>() => new None(typeof(T));

    public bool Covers(Type entityType) => false;
}
