using Apia.Memory.Vault;
using Apia.Query;

namespace Apia.Memory;

/// <summary>What a memory gives back over the given vaults and overrides, holding every condition to Apia's condition language.</summary>
public sealed class ComposedRecall(IVaults vaults, IOverrides overrides) : IRecall
{
    public IAsyncEnumerable<T> Aggregate<T>(IAggregateQuery<T> query)
        => overrides.Results(query, this).Match(
            results => results,
            _ => query.Results(new DeclaredRecall(this, query.GetType(), query.ReadTypes())));

    public Task<T> Projection<T>(IProjectionQuery<T> query)
        => overrides.Result(query, this).Match(
            result => result,
            _ => query.Result(new DeclaredRecall(this, query.GetType(), query.ReadTypes())));

    public IVault<T> Vault<T>()
        => new ValuedVault<T>(new TranslatableVault<T>(vaults.Vault<T>()));
}
