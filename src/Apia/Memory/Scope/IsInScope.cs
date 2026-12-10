using System.Linq.Expressions;
using Apia.Memory.Entities;

namespace Apia.Memory.Scope;

/// <summary>
/// The condition the scopes state for an entity, one that every entity meets where no scope covers it
/// or its scope answers <see cref="IScope{T}.Includes"/> alone.
/// </summary>
public sealed class IsInScope<T>(IScopes scopes)
    : ConditionEnvelope<T>(() =>
        scopes.Scope<T>()
            .Match(
                scope =>
                    scope.Condition()
                        .Match(stated => stated, _ => UnnarrowedStatement()),
                _ => UnnarrowedStatement()
            )
    )
{
    private static Expression<Func<T, bool>> UnnarrowedStatement() =>
        new AlwaysTrue<T>()
            .Statement();
}
