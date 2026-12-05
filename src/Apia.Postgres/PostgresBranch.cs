using Apia;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Apia.Query;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>A unit of work on Postgres that commits atomically and is spent once committed.</summary>
public sealed class PostgresBranch : IBranch
{
    private readonly IDocumentSession session;
    private readonly IBranch inner;

    public PostgresBranch(
        IDocumentStore store,
        IIdentities identities,
        IWarps warps,
        IGuard commits,
        IStoresIn<IDocumentSession> stores)
    {
        session = store.LightweightSession();
        inner = new StoreBranch(
            new SpecialisedStores<IDocumentSession>(new PostgresStores(session), stores, session),
            identities,
            warps,
            new PatientCommitStep(
                store,
                stores,
                new QueuedCommitStep(commits, new PostgresCommitStep(store, stores))));
    }

    public IRecall Recall() => inner.Recall();

    public Task Save<T>(T entity) => inner.Save(entity);

    public Task Delete<T>(Guid id) => inner.Delete<T>(id);

    public async Task<OneOf<Committed, Stale>> Commit()
    {
        try
        {
            return await inner.Commit();
        }
        finally
        {
            await session.DisposeAsync();
        }
    }
}
