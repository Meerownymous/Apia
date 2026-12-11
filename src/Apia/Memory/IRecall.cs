using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Memory;

/// <summary>What is kept, read through queries or entity by entity.</summary>
public interface IRecall
{
    /// <summary>The results of the given aggregate query.</summary>
    IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query);

    /// <summary>The result of the given projection query.</summary>
    Task<T> Projection<T>(IProjectionQuery<T> query);

    /// <summary>The entities; those without an identity throw InvalidOperationException.</summary>
    IEntities<T> Entities<T>();
}
