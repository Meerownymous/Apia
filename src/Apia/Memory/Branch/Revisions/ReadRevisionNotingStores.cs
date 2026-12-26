using Apia.Memory.Store;

namespace Apia.Memory.Branch.Revisions;

/// <summary>Stores that note the revision of each kind of entity they read.</summary>
// A read of posts notes Revision<Post>.
public sealed class ReadRevisionNotingStores(IStores inner, Action<Type> note) : IStores
{
    public IStore<T> Store<T>() =>
        new ReadRevisionNotingStore<T>(
            inner.Store<T>(),
            () => note(typeof(Revision<T>))
        );

    /// <summary>Store that notes the revision of its kind at each read.</summary>
    private sealed class ReadRevisionNotingStore<T>(IStore<T> inner, Action note)
        : StoreEnvelope<T>(
            id =>
            {
                note();
                return inner.Entity(id);
            },
            inner.Versions,
            () => new StreamStartNotingEntities<T>(inner.All(), note),
            conditions =>
                new StreamStartNotingEntities<T>(
                    inner.Matching(conditions),
                    note
                ),
            inner.Write
        );

    /// <summary>Entities that note the start of each stream.</summary>
    // Asking for a stream without reading it notes nothing.
    private sealed class StreamStartNotingEntities<T>(IAsyncEnumerable<T> inner, Action note) : IAsyncEnumerable<T>
    {
        public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken)
        {
            note();
            return inner.GetAsyncEnumerator(cancellationToken);
        }
    }
}
