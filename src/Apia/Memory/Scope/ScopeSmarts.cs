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

    /// <summary>Whether one of these scopes covers the entity.</summary>
    public static bool Covers<T>(this IScopes scopes) =>
        scopes.Scope<T>()
            .Match(scope => true, _ => false);
}
