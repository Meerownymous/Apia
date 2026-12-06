using Apia;
using Apia.Identity;
using Apia.Memory.Store;
using Apia.Memory.Vault;
using Marten;

namespace Apia.Postgres;

/// <summary>The vaults of a Postgres memory, one per entity type.</summary>
public sealed class PostgresVaults(IDocumentStore store, IIdentities identities, IStoresIn<IDocumentSession> stores)
    : IVaults
{
    public IVault<T> Vault<T>() => new PostgresVault<T>(store, identities, stores);
}
