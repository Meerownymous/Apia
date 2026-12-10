using Apia.Composition;
using Apia.Identity;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Marten;

namespace Apia.Postgres;

/// <summary>
/// The stores of one Postgres session, all writing through its transaction: a specialised store where the
/// memory was composed with one, Marten's document table for every other type, the commits of each type among them.
/// </summary>
public sealed class PostgresStores(
    IDocumentSession session, IIdentities identities, IStoresPerCommit<IDocumentSession> specialised
)
    : IStores
{
    private readonly IIdentities known = identities.With(new TypeCommitId());

    public IStore<T> Store<T>() =>
        specialised.Store<T>(session)
            .Match(
                store => store,
                _ =>
                    new PostgresStore<T>(
                        session,
                        new GivenIdentity<T>(known)
                    )
            );
}
