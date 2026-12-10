namespace Apia.Memory.Scope;

/// <summary>
/// Fluent composition of <see cref="IScopes"/>: <c>new EmptyScopes().With(new
/// AuthorScope(authorId))</c>.
/// </summary>
public static class ScopeSmarts
{
    /// <summary>These scopes, extended by the rule for one more entity type.</summary>
    public static IScopes With<T>(this IScopes scopes, IScope<T> scope) =>
        new ScopesWith<T>(scopes, scope);
}
