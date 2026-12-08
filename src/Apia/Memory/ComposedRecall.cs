using Apia.Memory.Vault;
using Apia.Query;

namespace Apia.Memory;

/// <summary>
/// What a memory gives back over the given vaults and warps: a query answers through its warp or itself, and
/// every condition is held to Apia's condition language.
/// </summary>
public sealed class ComposedRecall(IVaults vaults, IWarps warps) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query) =>
        warps.Results(query, this, new UnscopedConditions())
            .Match(
                results => results,
                _ => query.Results(this)
            );

    public Task<T> Projection<T>(IProjectionQuery<T> query) =>
        warps.Result(query, this)
            .Match(
                result => result,
                _ => query.Result(this)
            );

    public IVault<T> Vault<T>() =>
        new ValuedVault<T>(
            new TranslatableVault<T>(vaults.Vault<T>())
        );
}
