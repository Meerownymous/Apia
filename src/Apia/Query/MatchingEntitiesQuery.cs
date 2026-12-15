using System.Linq.Expressions;

namespace Apia.Query;

/// <summary>A query for every entity that satisfies all given conditions.</summary>
public sealed class MatchingEntitiesQuery<T>(IReadOnlyList<Expression<Func<T, bool>>> conditions)
    : AggregateQueryEnvelope<T>(recall =>
        recall.Entities<T>()
            .Matching(
                conditions.ToArray()
            )
    )
{
    public override string ToString() =>
        $"MatchingEntitiesQuery {{ Entity = {typeof(T)}, Conditions = [{string.Join(", ", conditions)}] }}";
}
