using Apia.Identity;
using Apia.Memory.Store;
using Apia.Memory.Entities;
using Marten;

namespace Apia.Postgres;

/// <summary>The entities of a Postgres memory, read per entity type.</summary>
public sealed class PostgresEntitiesByType(IDocumentStore store, IIdentities identities, IStoresPerCommit<IDocumentSession> stores)
    : IEntitiesByType
{
    public IEntities<T> Entities<T>() => new PostgresEntities<T>(store, identities, stores);
}
