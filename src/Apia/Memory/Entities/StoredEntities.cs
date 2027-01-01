using Apia.Memory.Store;
using OneOf;
using Replycate;

namespace Apia.Memory.Entities;

/// <summary>Entities in a store.</summary>
public sealed class StoredEntities<T>(IStore<T> store)
    : EntitiesEnvelope<T>(
        async id =>
            id != Guid.Empty && await store.Entity(id) is { Value: Versioned<T> stored } ? stored.Entity : new NoSuch<Guid>(id),
        store.All,
        store.Matching
    );
