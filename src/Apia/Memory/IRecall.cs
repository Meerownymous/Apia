using Apia.Memory.Entities;
using Apia.Query;

namespace Apia.Memory;

/// <summary>Side of a memory that reads, through queries or entity by entity.</summary>
public interface IRecall
{
    /// <summary>Results of the query.</summary>
    IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query);

    /// <summary>Result of the query.</summary>
    Task<T> Projection<T>(IProjectionQuery<T> query);

    /// <summary>Entities of one kind.</summary>
    // Throws InvalidOperationException for a kind without an identity.
    IEntities<T> Entities<T>();
}
