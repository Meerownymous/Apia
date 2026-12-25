using System.Linq.Expressions;
using Apia.Memory.Entities;

namespace Apia.Tests.Counting;

/// <summary>Entities that note the conditions of each read with conditions.</summary>
public sealed class ConditionNotingEntities<T>(
    IEntities<T> inner,
    List<IReadOnlyCollection<Expression<Func<T, bool>>>> askedConditions
)
    : EntitiesEnvelope<T>(
        inner.Entity,
        inner.All,
        conditions =>
        {
            askedConditions.Add(conditions);
            return inner.Matching(conditions);
        }
    );
