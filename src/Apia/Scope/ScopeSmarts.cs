namespace Apia.Scope;

/// <summary>Fluent composition of <see cref="IScopes{TFilter}"/> out of <see cref="ScopeWith{TEntity,TFilter}"/>.</summary>
public static class ScopeSmarts
{
    /// <summary>These scopes, extended by the rule for one further entity type.</summary>
    public static IScopes<TFilter> With<T, TFilter>(this IScopes<TFilter> scopes, IScope<T, TFilter> scope)
        => new ScopeWith<T, TFilter>(scopes, scope);
}
