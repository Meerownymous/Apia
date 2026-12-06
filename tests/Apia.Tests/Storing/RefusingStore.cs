using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Tests.Storing;

/// <summary>A store holding nothing, which throws on every write as a medium does when it fails.</summary>
public sealed class RefusingStore<T> : IStore<T>
{
    public Task<OneOf<Versioned<T>, NotFound>> Entity(Guid id)
        => Task.FromResult<OneOf<Versioned<T>, NotFound>>(new NotFound());

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids)
        => Task.FromResult<IReadOnlyDictionary<Guid, Guid>>(new Dictionary<Guid, Guid>());

    public IAsyncEnumerable<T> All() => AsyncEnumerable.Empty<T>();

    public IAsyncEnumerable<T> Matching(params Expression<Func<T, bool>>[] conditions) => AsyncEnumerable.Empty<T>();

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(
        IReadOnlyCollection<Guid> ids, IReadOnlyCollection<T> saved, IReadOnlyCollection<Guid> removed)
        => saved.Count == 0 && removed.Count == 0
            ? Versions(ids)
            : throw new IOException($"The store of {typeof(T).Name} refuses every write.");
}
