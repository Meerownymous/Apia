using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Tests.Storing;

/// <summary>
/// A store whose All stream tells it has begun once it holds its first entity, and reads on past it only once the
/// gate opens; every other call goes straight through.
/// </summary>
public sealed class GatedStreamStore<T>(TaskCompletionSource begun, Task gate, IStore<T> inner) : IStore<T>
{
    public Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id) => inner.Entity(id);

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids) => inner.Versions(ids);

    public async IAsyncEnumerable<T> All()
    {
        await foreach (var entity in inner.All())
        {
            begun.TrySetResult();
            yield return entity;
            await gate;
        }
    }

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        inner.Matching(conditions);

    public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads) =>
        inner.Write(saved, removed, reads);
}
