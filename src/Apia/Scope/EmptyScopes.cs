using OneOf;

namespace Apia.Scope;

/// <summary>Scopes holding nothing yet: the start of every composition, extended with <c>With</c>.</summary>
public sealed class EmptyScopes<TFilter> : IScopes<TFilter>
{
    public OneOf<IScope<T, TFilter>, None> Scope<T>() => new None(typeof(T));

    public bool Covers(Type entityType) => false;
}
