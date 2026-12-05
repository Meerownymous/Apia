using System.Data;
using Apia;
using Apia.Memory.Branch;
using Apia.Memory.Branch.Commit;
using Apia.Memory.Store;
using Marten;
using OneOf;

namespace Apia.Postgres;

/// <summary>
/// A commit on Postgres that happens atomically, throwing when the database refuses it so
/// <see cref="PatientCommitStep"/> can judge the refusal.
/// </summary>
public sealed class PostgresCommitStep(IDocumentStore store, IStoresIn<IDocumentSession> stores) : ICommitStep
{
    public async Task<OneOf<Committed, Stale>> Outcome(IStagings staged)
    {
        await using var session = store.LightweightSession(IsolationLevel.Serializable);
        var outcome = await new StoreCommitStep(new SpecialisedStores<IDocumentSession>(new PostgresStores(session), stores, session)).Outcome(staged);
        // A stale outcome stages nothing, so this saves only a committed outcome's writes.
        await session.SaveChangesAsync();
        return outcome;
    }
}
