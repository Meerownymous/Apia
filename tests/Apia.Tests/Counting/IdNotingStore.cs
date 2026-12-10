using Apia.Memory.Store;
using OneOf;
using System.Linq.Expressions;

namespace Apia.Tests.Counting;

/// <summary>The given store, noting the ids of every question it is asked, one entry per question.</summary>
public sealed class IdNotingStore<T>(IStore<T> inner, List<IReadOnlyCollection<Guid>> askedIds)
    : IStore<T>
{
    public Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
    {
        askedIds.Add(new[] { id });
        return inner.Entity(id);
    }

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
    {
        askedIds.Add(ids);
        return inner.Versions(ids);
    }

    public IAsyncEnumerable<T> All() => inner.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        inner.Matching(conditions);

    public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads) =>
        inner.Write(saved, removed, reads);
}
