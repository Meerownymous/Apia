using Apia.Memory.Store;
using Apia.Memory.Entities;
using OneOf;
using System.Linq.Expressions;

namespace Apia.Tests.Counting;

/// <summary>The given entities, noting the conditions of every narrowed read, one entry per read.</summary>
public sealed class ConditionNotingEntities<T>(
    IEntities<T> inner,
    List<IReadOnlyCollection<Expression<Func<T, bool>>>> asked
)
    : IEntities<T>
{
    public Task<OneOf<T, NotFound>> Entity(Guid id) => inner.Entity(id);

    public IAsyncEnumerable<T> All() => inner.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions)
    {
        asked.Add(conditions);
        return inner.Matching(conditions);
    }
}
