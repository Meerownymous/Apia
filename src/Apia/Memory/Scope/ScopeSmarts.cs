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

    /// <summary>Whether these scopes let the entity be saved, as they do where none covers it.</summary>
    public static bool CanWrite<T>(this IScopes scopes, T entity) =>
        scopes.Scope<T>()
            .Match(scope => scope.CanWrite(entity), _ => true);

    /// <summary>Whether these scopes let the entity be removed, as they do where none covers it.</summary>
    public static bool CanDelete<T>(this IScopes scopes, T entity) =>
        scopes.Scope<T>()
            .Match(scope => scope.CanDelete(entity), _ => true);

    /// <summary>Whether one of these scopes covers the entity.</summary>
    public static bool Covers<T>(this IScopes scopes) =>
        scopes.Scope<T>()
            .Match(_ => true, _ => false);
}
