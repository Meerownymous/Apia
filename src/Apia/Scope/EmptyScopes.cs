using OneOf;

namespace Apia.Scope;

/// <summary>An empty collection of scopes, holding no entity type yet. The root a composition extends with <c>With</c>.</summary>
public sealed class EmptyScopes<TFilter> : IScopes<TFilter>
{
    public OneOf<IScope<T, TFilter>, None> Scope<T>() => new None();
}
