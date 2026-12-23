using System.Linq.Expressions;

namespace Apia.Query;

/// <summary>Counts of entities.</summary>
public interface IEntityCounts
{
    /// <summary>The number of entities satisfying all given conditions; of every one when none is given.</summary>
    Task<int> Count<T>(IReadOnlyList<Expression<Func<T, bool>>> conditions);
}
