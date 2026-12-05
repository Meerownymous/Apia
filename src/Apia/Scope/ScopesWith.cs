using OneOf;

namespace Apia.Scope;

/// <summary>The given scopes combined with the rule for one more entity type.</summary>
public sealed class ScopesWith<TEntity, TFilter>(IScopes<TFilter> inner, IScope<TEntity, TFilter> scope)
    : IScopes<TFilter>
{
    public OneOf<IScope<T, TFilter>, None> Scope<T>()
        => scope is IScope<T, TFilter> given
            ? OneOf<IScope<T, TFilter>, None>.FromT0(given)
            : inner.Scope<T>();
}
