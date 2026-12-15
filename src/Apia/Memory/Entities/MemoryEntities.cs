using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Entities;

/// <summary>The entities that the given memory reads.</summary>
public sealed class MemoryEntities<T>(IMemory memory) : IEntities<T>
{
    public Task<OneOf<T, NotFound>> Entity(Guid id) =>
        memory.Recall()
            .Entities<T>()
            .Entity(id);

    public IAsyncEnumerable<T> All() =>
        memory.Recall()
            .Entities<T>()
            .All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        memory.Recall()
            .Entities<T>()
            .Matching(conditions);
}
