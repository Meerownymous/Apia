using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Tests.Storing;

/// <summary>A store whose point reads wait until the gate opens; every other call goes straight through.</summary>
public sealed class GatedStore<T>(Task gate, IStore<T> inner) : IStore<T>
{
    public async Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
    {
        await gate;
        return await inner.Entity(id);
    }

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids) => inner.Versions(ids);

    public IAsyncEnumerable<T> All() => inner.All();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) =>
        inner.Matching(conditions);

    public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads) =>
        inner.Write(saved, removed, reads);
}
