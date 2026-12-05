using OneOf;

namespace Apia.Scope;

/// <summary>Scopes holding nothing yet, the root a composition extends with <c>With</c>.</summary>
public sealed class EmptyScopes<TFilter> : IScopes<TFilter>
{
    public OneOf<IScope<T, TFilter>, None> Scope<T>() => new None();

    public bool Covers(Type entityType) => false;
}
