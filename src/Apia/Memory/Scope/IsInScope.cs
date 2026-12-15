using System.Linq.Expressions;
using Apia.Memory.Entities;

namespace Apia.Memory.Scope;

/// <summary>
/// The condition of an entity's scope, which every entity meets where no scope covers it or its scope has no condition.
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
