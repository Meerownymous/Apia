using System.Linq.Expressions;
using OneOf;

namespace Apia.Tests.Counting;

/// <summary>
/// A store that writes every question it is asked for stored entities into the given list, one entry
/// per question naming the ids it carried. What a test counts is therefore questions, not milliseconds:
/// a cost that grows with the stored count shows as a count that grows with the ids a branch read.
/// </summary>
public sealed class RecordedEntityStore<T>(IEntityStore<T> inner, List<IReadOnlyCollection<Guid>> asked)
    : IEntityStore<T> where T : notnull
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

    public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed)
        => inner.Write(saved, removed);
}
