using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Scope;

/// <summary>The scope of one entity among the given scopes, which forbids every change where none covers it.</summary>
public sealed class EntityScope<T>(IScopes scopes)
    : ScopeEnvelope<T>(
        entity =>
            scopes.Scope<T>()
                .Match(scope => scope.Includes(entity), _ => true),
        entity =>
            scopes.Scope<T>()
                .Match(scope => scope.CanWrite(entity), _ => false),
        entity =>
            scopes.Scope<T>()
                .Match(scope => scope.CanDelete(entity), _ => false),
        () =>
            scopes.Scope<T>()
                .Match<OneOf<Expression<Func<T, bool>>, None>>(scope => scope.Condition(), none => none)
    );
