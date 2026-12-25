using System.Linq.Expressions;

namespace Apia.Query;

/// <summary>Terms of a count of entities that satisfy all conditions.</summary>
public sealed class MatchingCountTerms<T>(IReadOnlyList<Expression<Func<T, bool>>> conditions) : ICountTerms
{
    public Task<int> Number(IEntityCounts counts) => counts.Count(conditions);
}
