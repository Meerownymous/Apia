using Apia.Memory;

namespace Apia.Query;

/// <summary>A way of its own to the answer of one projection query, giving the same result as the query itself.</summary>
public interface IProjectionWarp<in TQuery, T> where TQuery : IProjectionQuery<T>
{
    /// <summary>The entity types it reads past the recall, such as those a statement of its own selects from.</summary>
    IEnumerable<Type> ReadTypes();

    /// <summary>The result of the given query.</summary>
    Task<T> Result(TQuery query, IRecall recall);
}
