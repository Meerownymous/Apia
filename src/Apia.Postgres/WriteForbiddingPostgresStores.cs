using Apia.Identity;
using Apia.Memory.Store;
using Marten;

namespace Apia.Postgres;

/// <summary>Stores that read Marten's tables and throw InvalidOperationException at every write.</summary>
public sealed class WriteForbiddingPostgresStores(
    IDocumentSession session,
    IIdentities identities,
    IChangeStagingStores<IDocumentSession> changeStagingStores
)
    : IStores
{
    public IStore<T> Store<T>() => new WriteForbiddingPostgresStore<T>(session, identities, changeStagingStores);

    /// <summary>A store that reads Marten's table and throws InvalidOperationException at every write.</summary>
    private sealed class WriteForbiddingPostgresStore<T>(
        IDocumentSession session,
        IIdentities identities,
        IChangeStagingStores<IDocumentSession> changeStagingStores
    )
        : StoreEnvelope<T>(
            id =>
                Answer(
                    session,
                    identities,
                    changeStagingStores,
                    store => store.Entity(id)
                ),
            ids =>
                Answer(
                    session,
                    identities,
                    changeStagingStores,
                    store => store.Versions(ids)
                ),
            // When an entity is first streamed, Marten adds a table of versions to the session. This is not safe while
            // another stream does the same, so each stream gets a session of its own.
            () =>
                OwnSessionEntities(
                    session.DocumentStore,
                    own =>
                        SessionStore(own, identities, changeStagingStores)
                            .All()
                ),
            conditions =>
                OwnSessionEntities(
                    session.DocumentStore,
                    own =>
                        SessionStore(own, identities, changeStagingStores)
                            .Matching(conditions)
                ),
            (_, _, _) =>
                throw new InvalidOperationException(
                    $"The entities of {typeof(T).Name} were written past a commit. A commit to Postgres writes them in "
                    + "its own transaction: save through a branch and commit it."
                )
        )
    {
        /// <summary>What the store of these entities answers.</summary>
        private static Task<TAnswer> Answer<TAnswer>(
            IDocumentSession session,
            IIdentities identities,
            IChangeStagingStores<IDocumentSession> changeStagingStores,
            Func<IStore<T>, Task<TAnswer>> storeAsAnswer
        ) =>
            changeStagingStores.Store<T>(session)
                .Match(
                    // A change staging store may keep something in its session, so it gets a session of its own.
                    _ => OwnSessionAnswer(session.DocumentStore, identities, changeStagingStores, storeAsAnswer),
                    // Marten runs each command of a session on its own connection from the pool. So one session is
                    // enough for every read by id.
                    _ =>
                        storeAsAnswer(
                            new PostgresStore<T>(
                                session,
                                new IdVerifyingIdentity<T>(identities)
                            )
                        )
                );

        /// <summary>What the store of these entities answers, in a session that is closed afterwards.</summary>
        private static async Task<TAnswer> OwnSessionAnswer<TAnswer>(
            IDocumentStore documents,
            IIdentities identities,
            IChangeStagingStores<IDocumentSession> changeStagingStores,
            Func<IStore<T>, Task<TAnswer>> storeAsAnswer
        )
        {
            await using var own = documents.LightweightSession();
            return await storeAsAnswer(
                SessionStore(own, identities, changeStagingStores)
            );
        }

        /// <summary>The entities, streamed in a session that is closed at the end.</summary>
        private static async IAsyncEnumerable<T> OwnSessionEntities(
            IDocumentStore documents, Func<IDocumentSession, IAsyncEnumerable<T>> sessionAsEntities
        )
        {
            await using var own = documents.LightweightSession();
            await foreach (var entity in sessionAsEntities(own))
                yield return entity;
        }

        /// <summary>The store of these entities in this session.</summary>
        private static IStore<T> SessionStore(
            IDocumentSession session, IIdentities identities, IChangeStagingStores<IDocumentSession> changeStagingStores
        ) =>
            new PostgresStores(session, identities, changeStagingStores)
                .Store<T>();
    }
}
