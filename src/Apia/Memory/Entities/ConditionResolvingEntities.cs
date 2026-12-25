namespace Apia.Memory.Entities;

/// <summary>The given entities, which compute the values in a condition before they read.</summary>
// A condition with DateTime.UtcNow then has one time for the whole read.
public sealed class ConditionResolvingEntities<T>(IEntities<T> inner)
    : EntitiesEnvelope<T>(
        inner.Entity,
        inner.All,
        conditions =>
            inner.Matching(
                conditions.Select(condition =>
                    new ValueResolvingCondition<T>(condition)
                        .Statement()
                ).ToArray()
            )
    );
