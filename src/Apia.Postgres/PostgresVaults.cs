using Apia;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using Marten;

namespace Apia.Postgres;

/// <summary>
/// The vaults of a Postgres memory, one per entity type: a type with a specialised store is read through that
/// store, every other type through Marten's query session.
/// </summary>
public sealed class PostgresVaults(IDocumentStore store, IStoresIn<IDocumentSession> stores) : IVaults
{
    public IVault<T> Vault<T>()
        => stores.Includes<T>()
            ? new SpecialisedPostgresVault<T>(store, stores)
            : new PostgresVault<T>(store);
}
