using Apia.Memory.Store;
using OneOf;

namespace Apia.Memory.Branch.Revisions;

/// <summary>
/// The given store of revisions, which reads the versions of all revisions at once, on the first read.
/// </summary>
public sealed class RevisionStore<T> : StoreEnvelope<Revision<T>>
{
    /// <summary>The given store of revisions, with no versions read yet.</summary>
    public RevisionStore(IStore<Revision<T>> inner)
        : this(
            inner,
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
