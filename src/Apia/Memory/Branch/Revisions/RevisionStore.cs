using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Revisions;

/// <summary>Store of revisions.</summary>
public sealed class RevisionStore<T> : StoreEnvelope<Revision<T>>
{
    public RevisionStore(IStore<Revision<T>> inner)
        : this(
            inner,
            // One read brings all versions, which saves a round trip for each.
            new Lazy<Task<IReadOnlyDictionary<Guid, Guid>>>(() => inner.Versions(new RevisionIds()))
        )
    {
    }

    private RevisionStore(IStore<Revision<T>> inner, Lazy<Task<IReadOnlyDictionary<Guid, Guid>>> versions)
        : base(
            async Task<OneOf<Versioned<Revision<T>>, NotFound>> (id) =>
                (await versions.Value).TryGetValue(id, out var version)
                    ? new Versioned<Revision<T>>(
                        new Revision<T>(id),
                        version
                    )
                    : new NotFound(id),
            inner.Versions,
            inner.All,
            inner.Matching,
            inner.Write
        )
    {
    }
}
