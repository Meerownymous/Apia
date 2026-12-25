using Apia.Memory.Entities;

namespace Apia.Memory.Scope;

/// <summary>The condition that an entity is in its scope.</summary>
// Every entity satisfies it if no scope covers the entity or the scope has no condition.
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
