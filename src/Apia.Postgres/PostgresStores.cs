using Apia.Identity;
using Apia.Memory.Store;
using Marten;

namespace Apia.Postgres;

/// <summary>The stores of one Marten session.</summary>
// An entity with a change staging store uses that one, and every other entity is in a table of Marten.
public sealed class PostgresStores(
    IDocumentSession session, IIdentities identities, IChangeStagingStores<IDocumentSession> changeStagingStores
)
    : IStores
{
    public IStore<T> Store<T>() =>
        changeStagingStores.Store<T>(session)
            .Match(
                store => store,
                _ =>
                    new PostgresStore<T>(
                        session,
                        new IdVerifyingIdentity<T>(identities)
                    )
            );
}
