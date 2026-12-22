using Apia.Memory.Entities;

namespace Apia.Memory.Scope;

/// <summary>
/// The condition of an entity's scope, which every entity meets where no scope covers it or its scope has no condition.
/// </summary>
public sealed class IsInScope<T>(IScopes scopes)
    : ConditionEnvelope<T>(() =>
        new ScopeNarrowing<T>(scopes)
            .Condition()
            .Match(
                condition => condition.Statement(),
                _ =>
                    new AlwaysTrue<T>()
                        .Statement()
            )
    );
