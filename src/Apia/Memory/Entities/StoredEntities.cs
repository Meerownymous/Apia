using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>Read access to the entities of type T held by one store.</summary>
public sealed class StoredEntities<T>(IStore<T> store) : IEntities<T>
{
    public async Task<OneOf<T, NotFound>> Entity(Guid id) =>
        await store.Entity(id) is { Value: Versioned<T> stored } ? stored.Entity : new NotFound(id);

    public IAsyncEnumerable<T> All() => store.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        store.Matching(conditions);
}
