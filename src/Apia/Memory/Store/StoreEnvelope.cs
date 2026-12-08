using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>Answers as the given <see cref="IStore{T}"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class StoreEnvelope<T> : IStore<T>
{
    private readonly IStore<T> inner;

    /// <summary>Answers as the one given.</summary>
    public StoreEnvelope(IStore<T> inner) => this.inner = inner;

    public Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id) => inner.Entity(id);

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids) => inner.Versions(ids);

    public IAsyncEnumerable<T> All() => inner.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) => inner.Matching(conditions);

    public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads read) => inner.Write(saved, removed, read);
}
