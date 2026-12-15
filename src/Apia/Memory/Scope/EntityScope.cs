using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>The scope of one entity among the given scopes, which forbids every change where none covers it.</summary>
public sealed class EntityScope<T>(IScopes scopes) : IScope<T>
{
    public bool Includes(T entity) =>
        scopes.Scope<T>()
            .Match(scope => scope.Includes(entity), _ => true);

    public bool CanWrite(T entity) =>
        scopes.Scope<T>()
            .Match(scope => scope.CanWrite(entity), _ => false);

    public bool CanDelete(T entity) =>
        scopes.Scope<T>()
            .Match(scope => scope.CanDelete(entity), _ => false);

    public OneOf<Expression<Func<T, bool>>, None> Condition() =>
        scopes.Scope<T>()
            .Match<OneOf<Expression<Func<T, bool>>, None>>(scope => scope.Condition(), none => none);
}
