using Apia.Memory.Vault;
using Apia.Query;

namespace Apia.Memory;

/// <summary>What a memory gives back, asked as queries or read through vaults.</summary>
public interface IRecall
{
    /// <summary>The results of the given aggregate query, from its registered override or from the query itself through the vaults it declared.</summary>
    IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query);

    /// <summary>The result of the given projection query, from its registered override or from the query itself through the vaults it declared.</summary>
    Task<T> Projection<T>(IProjectionQuery<T> query);

    /// <summary>Read access to the entities of type T.</summary>
    IVault<T> Vault<T>();
}
