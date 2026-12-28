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

    /// <summary>Store that reads Marten's table and throws InvalidOperationException at every write.</summary>
    private sealed class WriteForbiddingPostgresStore<T>(
        IDocumentSession session,
        IIdentities identities,
        IChangeStagingStores<IDocumentSession> changeStagingStores
    )
        : StoreEnvelope<T>(
            id =>
                AnswerOfStore(
                    session,
                    identities,
                    changeStagingStores,
                    store => store.Entity(id)
                ),
            ids =>
                AnswerOfStore(
                    session,
                    identities,
                    changeStagingStores,
                    store => store.Versions(ids)
                ),
            () =>
                UnsharedSessionEntities(
                    session.DocumentStore,
                    own =>
                        SessionStore(own, identities, changeStagingStores)
                            .All()
                ),
            conditions =>
                UnsharedSessionEntities(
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
        private static Task<TAnswer> AnswerOfStore<TAnswer>(
            IDocumentSession session,
            IIdentities identities,
            IChangeStagingStores<IDocumentSession> changeStagingStores,
            Func<IStore<T>, Task<TAnswer>> storeAsAnswer
        ) =>
            changeStagingStores.Store<T>(session)
                .Match(
                    _ => OwnSessionAnswer(session.DocumentStore, identities, changeStagingStores, storeAsAnswer),
                    _ =>
                        storeAsAnswer(
                            new PostgresStore<T>(
                                session,
                                new IdVerifyingIdentity<T>(identities)
                            )
                        )
                );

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

        private static async IAsyncEnumerable<T> UnsharedSessionEntities(
            IDocumentStore documents, Func<IDocumentSession, IAsyncEnumerable<T>> sessionAsEntities
        )
        {
            await using var own = documents.LightweightSession();
            await foreach (var entity in sessionAsEntities(own))
                yield return entity;
        }

        private static IStore<T> SessionStore(
            IDocumentSession session, IIdentities identities, IChangeStagingStores<IDocumentSession> changeStagingStores
        ) =>
            new PostgresStores(session, identities, changeStagingStores)
                .Store<T>();
    }
}
