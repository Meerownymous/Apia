using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Tests.Storing;

/// <summary>A store that holds nothing and throws on every write.</summary>
public sealed class WriteRefusingStore<T> : IStore<T>
{
    public Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id) =>
        Task.FromResult<OneOf<Versioned<T>, NotFound>>(
            new NotFound(id)
        );

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids) =>
        Task.FromResult<IReadOnlyDictionary<Guid, Guid>>(new Dictionary<Guid, Guid>());

    public IAsyncEnumerable<T> All() => AsyncEnumerable.Empty<T>();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) => AsyncEnumerable.Empty<T>();

    public Task Write(IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed, Reads reads) =>
        throw new IOException($"The store of {typeof(T).Name} refuses every write.");
}
