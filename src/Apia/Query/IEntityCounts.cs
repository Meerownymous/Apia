using System.Linq.Expressions;

namespace Apia.Query;

/// <summary>Numbers of stored entities.</summary>
public interface IEntityCounts
{
    /// <summary>Number of entities that satisfy all conditions, or of all entities without a condition.</summary>
    Task<int> Count<T>(IReadOnlyList<Expression<Func<T, bool>>> conditions);
}
