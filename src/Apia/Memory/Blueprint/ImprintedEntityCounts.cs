using System.Linq.Expressions;
using Apia.Memory.Entities;
using Apia.Query;
using OneOf;

namespace Apia.Memory.Blueprint;

/// <summary>Counts of the entities that the features of a blueprint let through.</summary>
// The backend counts by the conditions that the features pass on to it. If a feature changes the entities after they are
// read, the recall counts.
public sealed class ImprintedEntityCounts(IBlueprint blueprint, IEntityCounts backendCounts, IEntityCounts recallCounts)
    : IEntityCounts
{
    public async Task<int> Count<T>(IReadOnlyList<Expression<Func<T, bool>>> conditions) => await
        new ImprintedConditions<T>(
            blueprint,
            conditions.Select(condition =>
                new ValueResolvingCondition<T>(condition)
                    .Statement()
            ).ToArray()
        ).Select(OneOf<Expression<Func<T, bool>>[], None>.FromT0)
            .FirstOrDefault(new None(typeof(T)))
            .Match(
                backendCounts.Count,
                _ => recallCounts.Count(conditions)
            );
}
