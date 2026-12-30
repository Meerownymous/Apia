namespace Apia.Memory.Entities;

/// <summary>Entities whose conditions use the same <c>DateTime.UtcNow</c> for the whole read.</summary>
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
