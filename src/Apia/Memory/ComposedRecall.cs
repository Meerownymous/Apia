using Apia.Memory.Vault;
using Apia.Query;

namespace Apia.Memory;

/// <summary>
/// A recall finished the moment it is constructed. A query runs against this recall, so a query reads
/// whatever this recall reads — the branch overlay and the scope decorator included — through the
/// vaults of the entity types it named, and through those alone.
/// <para>
/// Every vault it hands out narrows by conditions whose times name no time zone, which is where the
/// backends are held to one answer for a condition over a time — see
/// docs/adr/0015-a-conditions-times-reach-a-backend-without-a-zone.md.
/// </para>
/// </summary>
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

    public IVault<T> Vault<T>() => new ZonelessVault<T>(vaults.Vault<T>());
}
