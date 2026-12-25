using System.Linq.Expressions;

namespace Apia.Query;

/// <summary>The numbers of stored entities.</summary>
public interface IEntityCounts
{
    /// <summary>
    /// The number of entities that satisfy all given conditions, or of all entities if there is no condition.
    /// </summary>
    Task<int> Count<T>(IReadOnlyList<Expression<Func<T, bool>>> conditions);
}
