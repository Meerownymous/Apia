using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>The entities in the given store.</summary>
public sealed class StoredEntities<T>(IStore<T> store)
    : EntitiesEnvelope<T>(
        async id =>
            // An id of all zeroes identifies nothing.
            id != Guid.Empty && await store.Entity(id) is { Value: Versioned<T> stored } ? stored.Entity : new NotFound(id),
        store.All,
        store.Matching
    );
