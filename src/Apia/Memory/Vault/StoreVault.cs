using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Vault;

/// <summary>Read access to the entities of type T held by one store.</summary>
public sealed class StoreVault<T>(IStore<T> store) : IVault<T>
{
    public async Task<OneOf<T, NotFound>> Entity(Guid id)
        => (await store.Entity(id)).Match<OneOf<T, NotFound>>(stored => stored.Entity, missing => missing);

    public IAsyncEnumerable<T> All() => store.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
        => store.Matching(conditions);
}
