using Apia.Identity;
using Apia.Memory.Store;
using Marten;

namespace Apia.Postgres;

/// <summary>
/// The stores of one Marten session: the specialised store of the entities that have one, Marten's document table for
/// every other.
/// </summary>
public sealed class PostgresStores(
    IDocumentSession session, IIdentities identities, ITargetedStores<IDocumentSession> specialisedStores
)
    : IStores
{
    public IStore<T> Store<T>() =>
        specialisedStores.Store<T>(session)
            .Match(
                store => store,
                _ =>
                    new PostgresStore<T>(
                        session,
                        new IdVerifyingIdentity<T>(identities)
                    )
            );
}
