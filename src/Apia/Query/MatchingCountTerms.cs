using System.Linq.Expressions;

namespace Apia.Query;

/// <summary>The terms of a count of the entities that satisfy all given conditions.</summary>
public sealed class MatchingCountTerms<T>(IReadOnlyList<Expression<Func<T, bool>>> conditions) : ICountTerms
{
    public Task<int> Number(IEntityCounts counts) => counts.Count(conditions);
}
