using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>The entities in the given store.</summary>
public sealed class StoredEntities<T>(IStore<T> store) : IEntities<T>
{
    public async Task<OneOf<T, NotFound>> Entity(Guid id) =>
        // An id of all zeroes identifies nothing.
        id != Guid.Empty && await store.Entity(id) is { Value: Versioned<T> stored } ? stored.Entity : new NotFound(id);

    public IAsyncEnumerable<T> All() => store.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        store.Matching(conditions);
}
