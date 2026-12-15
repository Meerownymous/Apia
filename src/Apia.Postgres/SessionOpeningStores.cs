using Apia.Identity;
using Apia.Memory.Store;
using Marten;

namespace Apia.Postgres;

/// <summary>
/// Stores that open a session of their own for each read and refuse every write with InvalidOperationException.
/// </summary>
public sealed class SessionOpeningStores(
    IDocumentStore store, IIdentities identities, IChangeStagingStores<IDocumentSession> changeStagingStores
)
    : IStores
{
    public IStore<T> Store<T>() => new SessionOpeningStore<T>(store, identities, changeStagingStores);

    /// <summary>The entities, each read in a session of its own.</summary>
    private sealed class SessionOpeningStore<T>(
        IDocumentStore store, IIdentities identities, IChangeStagingStores<IDocumentSession> changeStagingStores
    )
        : StoreEnvelope<T>(
            async id =>
            {
                await using var session = store.LightweightSession();
                return await Opened(session, identities, changeStagingStores)
                    .Entity(id);
            },
            async ids =>
            {
                await using var session = store.LightweightSession();
                return await Opened(session, identities, changeStagingStores)
                    .Versions(ids);
            },
            () =>
                Streamed(
                    store,
                    session =>
                        Opened(session, identities, changeStagingStores)
                            .All()
                ),
            conditions =>
                Streamed(
                    store,
                    session =>
                        Opened(session, identities, changeStagingStores)
                            .Matching(conditions)
                ),
            (_, _, _) =>
                throw new InvalidOperationException(
                    $"The entities of {typeof(T).Name} were written past a commit. A commit to Postgres writes them in "
                    + "its own transaction: save through a branch and commit it."
                )
        )
    {
        /// <summary>The entities, streamed in a session that closes behind the last one.</summary>
        private static async IAsyncEnumerable<T> Streamed(
            IDocumentStore store, Func<IDocumentSession, IAsyncEnumerable<T>> sessionAsEntities
        )
        {
            await using var session = store.LightweightSession();
            await foreach (var entity in sessionAsEntities(session))
                yield return entity;
        }

        /// <summary>The store in the given session.</summary>
        private static IStore<T> Opened(
            IDocumentSession session, IIdentities identities, IChangeStagingStores<IDocumentSession> changeStagingStores
        ) =>
            new PostgresStores(session, identities, changeStagingStores)
                .Store<T>();
    }
}
