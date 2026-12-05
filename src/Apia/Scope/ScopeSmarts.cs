namespace Apia.Scope;

/// <summary>
/// Fluent composition of <see cref="IScopes{TFilter}"/>: <c>new EmptyScopes&lt;Guid&gt;().With(new
/// AuthorScope())</c>.
/// </summary>
public static class ScopeSmarts
{
    /// <summary>These scopes, extended by the rule for one more entity type.</summary>
    public static IScopes<TFilter> With<T, TFilter>(this IScopes<TFilter> scopes, IScope<T, TFilter> scope)
        => new ScopesWith<T, TFilter>(scopes, scope);
}
