using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>Entities that the given functions read.</summary>
public abstract class EntitiesEnvelope<T>(
    Func<Guid, Task<OneOf<T, NotFound>>> idAsEntity,
    Func<IAsyncEnumerable<T>> all,
    Func<Expression<Func<T, bool>>[], IAsyncEnumerable<T>> conditionsAsEntities
)
    : IEntities<T>
{
    /// <summary>Entities that behave as the given ones.</summary>
    public EntitiesEnvelope(IEntities<T> inner) : this(inner.Entity, inner.All, inner.Matching) { }

    public Task<OneOf<T, NotFound>> Entity(Guid id) => idAsEntity(id);

    public IAsyncEnumerable<T> All() => all();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        conditionsAsEntities(conditions);
}
