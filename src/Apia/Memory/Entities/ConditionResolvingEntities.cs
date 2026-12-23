namespace Apia.Memory.Entities;

/// <summary>The given entities, read by conditions whose values are evaluated beforehand.</summary>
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
