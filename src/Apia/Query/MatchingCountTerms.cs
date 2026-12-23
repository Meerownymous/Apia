using System.Linq.Expressions;

namespace Apia.Query;

/// <summary>The terms that count the entities satisfying all given conditions.</summary>
public sealed class MatchingCountTerms<T>(IReadOnlyList<Expression<Func<T, bool>>> conditions) : ICountTerms
{
    public Task<int> Number(IEntityCounts counts) => counts.Count(conditions);
}
