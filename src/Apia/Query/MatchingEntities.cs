using System.Linq.Expressions;
using Apia.Memory;

namespace Apia.Query;

/// <summary>Every entity of type T satisfying all given conditions, the question a branch remembers when its use case streams a narrowed vault.</summary>
public sealed class MatchingEntities<T>(IReadOnlyList<Expression<Func<T, bool>>> conditions)
    : AggregateQueryEnvelope<T>(recall => recall.Matching(conditions.ToArray()))
{
    public override string ToString() =>
        $"MatchingEntities {{ EntityType = {typeof(T).Name}, Conditions = [{string.Join(", ", conditions)}] }}";
}
