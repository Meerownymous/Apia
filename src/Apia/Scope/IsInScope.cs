using System.Linq.Expressions;
using Apia.Memory.Entities;

namespace Apia.Scope;

/// <summary>The condition a scope states, admitting every entity where the scope leaves its rule to <see cref="IScope{T}.Includes"/>.</summary>
public sealed class IsInScope<T>(IScope<T> scope)
    : ConditionEnvelope<T>(() =>
        scope.Condition()
            .Match(
                stated => stated,
                _ =>
                    new AlwaysTrue<T>()
                        .Statement()
            )
    );
