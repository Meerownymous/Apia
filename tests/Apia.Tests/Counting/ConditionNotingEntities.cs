using System.Linq.Expressions;
using Apia.Memory.Entities;

namespace Apia.Tests.Counting;

/// <summary>The given entities, noting the conditions of every narrowed read, one entry per read.</summary>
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
