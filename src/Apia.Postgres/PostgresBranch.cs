using Apia;
using Apia.Identity;
using Apia.Memory;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Query;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// A unit of work over one Marten session. Reads through the branch go to that session, which holds no
/// transaction open between them. The commit runs in a serializable transaction of its own, opened by
/// the commit step, so a commit on this backend is all or nothing and cannot interleave with another.
/// A transaction the database refuses is tried again while the branch's reads all stand as they were
/// read. The read session is closed when the branch commits, whatever the outcome.
/// </summary>
public sealed class PostgresBranch : IBranch
{
    private readonly IDocumentSession session;
    private readonly IBranch inner;

    public PostgresBranch(IDocumentStore store, IIdentities identities, IOverrides overrides, IBranches branches)
    {
        session = store.LightweightSession();
        inner = new StoreBranch(
            new PostgresStores(session),
            identities,
            overrides,
            branches,
            new PatientCommitStep(store, new PostgresCommitStep(store)));
    }

    public IMemory Memory() => inner.Memory();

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
