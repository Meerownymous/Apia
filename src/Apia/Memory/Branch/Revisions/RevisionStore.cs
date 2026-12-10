using System.Linq.Expressions;
using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Revisions;

/// <summary>The given store of revisions, each read at the version it had when the first one was read.</summary>
public sealed class RevisionStore<T>(IStore<Revision<T>> inner) : IStore<Revision<T>>
{
    private readonly Lazy<Task<IReadOnlyDictionary<Guid, Guid>>> versions = new(() =>
        inner.Versions(new RevisionIds())
    );

    public async Task<OneOf<Versioned<Revision<T>>, NotFound>> Entity(Guid id) =>
        (await versions.Value).TryGetValue(id, out var version)
            ? new Versioned<Revision<T>>(
                new Revision<T>(id),
                version
            )
            : new NotFound(id);

    public Task<IReadOnlyDictionary<Guid, Guid>> Versions(IReadOnlyCollection<Guid> ids) => inner.Versions(ids);

    public IAsyncEnumerable<Revision<T>> All() => inner.All();

    public IAsyncEnumerable<Revision<T>> Matching(params Expression<Func<Revision<T>, bool>>[] conditions) =>
        inner.Matching(conditions);

    public Task Write(IReadOnlyCollection<Revision<T>> saved, IReadOnlyCollection<Guid> removed, Reads reads) =>
        inner.Write(saved, removed, reads);
}
