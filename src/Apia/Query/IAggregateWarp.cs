using Apia.Memory;
using Apia.Memory.Entities;

namespace Apia.Query;

/// <summary>A way of its own to the answers of one aggregate query, giving the same results as the query itself.</summary>
public interface IAggregateWarp<in TQuery, T> where TQuery : IAggregateQuery<T>
{
    /// <summary>The entity types it reads past the recall, such as those a statement of its own selects from.</summary>
    IEnumerable<Type> ReadTypes();

    /// <summary>The results of the given query, narrowed by the given condition before any limit.</summary>
    IAsyncEnumerable<T> Results(TQuery query, IRecall recall, ICondition<T> condition);
}
