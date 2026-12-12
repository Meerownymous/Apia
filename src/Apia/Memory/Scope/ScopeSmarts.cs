namespace Apia.Memory.Scope;

/// <summary>
/// Fluent composition of <see cref="IScopes"/>: <c>new EmptyScopes().With(new
/// AuthorScope(authorId))</c>.
/// </summary>
public static class ScopeSmarts
{
    /// <summary>These scopes, extended by the rule for one more entity.</summary>
    public static IScopes With<T>(this IScopes scopes, IScope<T> scope) =>
        new ScopesWith<T>(scopes, scope);

    /// <summary>Whether a scope of these lets the entity be saved, which none does where none covers it.</summary>
    public static bool CanWrite<T>(this IScopes scopes, T entity) =>
        scopes.Scope<T>()
            .Match(scope => scope.CanWrite(entity), _ => false);

    /// <summary>Whether a scope of these lets the entity be removed, which none does where none covers it.</summary>
    public static bool CanDelete<T>(this IScopes scopes, T entity) =>
        scopes.Scope<T>()
            .Match(scope => scope.CanDelete(entity), _ => false);

    /// <summary>Whether one of these scopes covers the entity.</summary>
    public static bool Covers<T>(this IScopes scopes) =>
        scopes.Scope<T>()
            .Match(scope => true, _ => false);
}
