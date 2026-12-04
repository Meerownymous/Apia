using Apia.Memory.Vault;
using Apia.Query;

namespace Apia.Memory;

/// <summary>
/// A recall finished the moment it is constructed. A query runs against this recall, so a query reads
/// whatever this recall reads — the branch overlay and the scope decorator included — through the
/// vaults of the entity types it named, and through those alone.
/// <para>
/// Every vault it hands out narrows by conditions whose values are evaluated before the read, whose
/// times name no time zone, and which are held to Apia's condition language once their values stand as
/// values. This is the one place a condition passes on its way to any backend, so a caller's condition
/// and the condition a scope states are held to the same language and read a value the same way — see <see cref="Vault.IVault{T}.Matching"/>,
/// docs/adr/0005-every-backend-behaves-the-same.md and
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

    public IVault<T> Vault<T>()
        => new ValuedVault<T>(new TranslatableVault<T>(vaults.Vault<T>()));
}
