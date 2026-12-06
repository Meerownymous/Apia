using Apia.Memory.Store;
using OneOf;
using System.Linq.Expressions;

namespace Apia.Tests.Counting;

/// <summary>A store that records the ids of every question it is asked, one entry per question.</summary>
public sealed class RecordedStore<T>(IStore<T> inner, List<IReadOnlyCollection<Guid>> asked)
    : IStore<T>
{
    public Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
    {
        asked.Add(new[] { id });
        return inner.Entity(id);
    }

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
    {
        asked.Add(ids);
        return inner.Versions(ids);
    }

    public IAsyncEnumerable<T> All() => inner.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
        => inner.Matching(conditions);

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(
        IReadOnlyCollection<Guid> ids, IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed)
    {
        asked.Add(ids);
        return inner.Versions(ids, saved, removed);
    }
}
