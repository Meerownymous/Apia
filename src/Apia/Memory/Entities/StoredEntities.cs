using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>The entities in the given store.</summary>
public sealed class StoredEntities<T>(IStore<T> store)
    : EntitiesEnvelope<T>(
        async id =>
            // An id of all zeroes identifies nothing.
            // Every read by id passes here, and a Match would make a function for each.
#pragma warning disable STRICT1022
            id != Guid.Empty && await store.Entity(id) is { Value: Versioned<T> stored } ? stored.Entity : new NotFound(id),
#pragma warning restore STRICT1022
        store.All,
        store.Matching
    );
