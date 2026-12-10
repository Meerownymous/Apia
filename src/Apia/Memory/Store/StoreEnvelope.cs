using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>A store that answers as the one given.</summary>
public abstract class StoreEnvelope<T>(IStore<T> inner) : IStore<T>
{
    public Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id) => inner.Entity(id);

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids) => inner.Versions(ids);

    public IAsyncEnumerable<T> All() => inner.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) => inner.Matching(conditions);

    public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads) => inner.Write(saved, removed, reads);
}
