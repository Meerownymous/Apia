using System.Linq.Expressions;

namespace Apia.Query;

/// <summary>A query for every entity of type T that satisfies all given conditions.</summary>
public sealed class MatchingEntitiesQuery<T>(IReadOnlyList<Expression<Func<T, bool>>> conditions)
    : AggregateQueryEnvelope<T>(recall =>
        recall.Matching(
            conditions.ToArray()
        )
    )
{
    public override string ToString() =>
        $"MatchingEntitiesQuery {{ EntityType = {typeof(T).Name}, Conditions = [{string.Join(", ", conditions)}] }}";
}
