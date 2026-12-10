using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>Answers as the given <see cref="IEntities{T}"/> does; a class that is a composition of one wears this envelope.</summary>
public abstract class EntitiesEnvelope<T>(IEntities<T> inner) : IEntities<T>
{
    public Task<OneOf<T, NotFound>> Entity(Guid id) => inner.Entity(id);

    public IAsyncEnumerable<T> All() => inner.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) => inner.Matching(conditions);
}
