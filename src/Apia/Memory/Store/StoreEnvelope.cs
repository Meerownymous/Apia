using System.Linq.Expressions;
using OneOf;

namespace Apia.Memory.Store;

/// <summary>A store that answers as the given functions do.</summary>
public abstract class StoreEnvelope<T>(
    Func<Guid, Task<OneOf<Versioned<T>, NotFound>>> idAsEntity,
    Func<IReadOnlyCollection<Guid>, Task<IReadOnlyDictionary<Guid, Guid>>> idsAsVersions,
    Func<IAsyncEnumerable<T>> all,
    Func<Expression<Func<T, bool>>[], IAsyncEnumerable<T>> conditionsAsEntities,
    Func<IReadOnlyCollection<T>, IReadOnlyCollection<Guid>, Reads, Task> write
)
    : IStore<T>
{
    /// <summary>The store that answers as the one given.</summary>
    public StoreEnvelope(IStore<T> inner)
        : this(inner.Entity, inner.Versions, inner.All, inner.Matching, inner.Write)
    {
    }

    public Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id) => idAsEntity(id);

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids) => idsAsVersions(ids);

    public IAsyncEnumerable<T> All() => all();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        conditionsAsEntities(conditions);

    public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads) =>
        write(saved, removed, reads);
}
